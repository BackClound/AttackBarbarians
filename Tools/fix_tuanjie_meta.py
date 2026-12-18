#!/usr/bin/env python3
"""团结引擎(Tuanjie) -> Unity 6 的元数据修复脚本。

一次处理四类问题:
  1. .meta 里的 guid 是 Tuanjie 的 base64 形态(Unity 6 报 "does not have a valid GUID"),
     或者被上一次转换随手改成了随机 hex(资产引用因此全部丢失)。
     -> 用 Tuanjie 导出的 GuidDump.tsv 把 guid 写回真实值,并同步刷新所有 YAML 引用。
  2. .meta 正文被截断(只剩 fileFormatVersion + guid),导入器设置丢失。
     -> 从 --base 指定的"转换前"版本恢复正文,只替换 guid 行。
  3. 目录缺 .meta(例如 Assets/Scripts/_Assemblies/AB.Meta.meta 被误名成 AB.meta)。
     -> 补齐目录 meta。
  4. YAML 头 %TAG !u! tag:yousandi.cn,2023: 是 Tuanjie 的命名空间。
     -> 改写为 tag:unity3d.com,2011:

默认只试运行,加 --apply 才写盘。
"""

from __future__ import annotations

import argparse
import hashlib
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
# 报告里有中文,Windows 控制台若是 GBK 也别让它抛 UnicodeEncodeError
for _stream in (sys.stdout, sys.stderr):
    if hasattr(_stream, "reconfigure"):
        try:
            _stream.reconfigure(errors="replace")
        except Exception:
            pass
ASSETS = ROOT / "Assets"
PROJECT_SETTINGS = ROOT / "ProjectSettings"

HEX32 = re.compile(r"\A[0-9a-f]{32}\Z")
META_GUID = re.compile(r"(?m)^guid:[ \t]*(\S*)([ \t]*\r?)$")
YOUSANDI_TAG = re.compile(r"(?m)^%TAG[ \t]+!u![ \t]+tag:(?!unity3d\.com)[A-Za-z0-9.\-]+,\d+:[ \t]*\r?$")
UNITY_TAG = "%TAG !u! tag:unity3d.com,2011:"

# 需要扫描引用的 YAML 资产类型(.meta 之外)
YAML_EXTS = {
    ".unity", ".prefab", ".asset", ".mat", ".controller", ".anim", ".mask",
    ".playable", ".spriteatlas", ".guiskin", ".fontdata", ".overridecontroller",
    ".preset", ".asmdef", ".asmref",
}
SKIP_DIR_NAMES = {"_recovery", ".git", "library", "temp", "obj", "logs"}

# 注意 braces 要转义:正文里的 externalObjects: {} 会被 str.format 当成占位符
FOLDER_META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def read_bytes(path: Path) -> bytes:
    return path.read_bytes()


def text_of(raw: bytes) -> str:
    return raw.decode("utf-8", errors="surrogateescape")


def bytes_of(text: str) -> bytes:
    return text.encode("utf-8", errors="surrogateescape")


def is_binary(raw: bytes) -> bool:
    return b"\x00" in raw[:8192]


def rel(path: Path) -> str:
    return path.relative_to(ROOT).as_posix()


def git_show(rev: str, repo_path: str) -> bytes | None:
    proc = subprocess.run(
        ["git", "show", f"{rev}:{repo_path}"],
        cwd=ROOT, capture_output=True,
    )
    return proc.stdout if proc.returncode == 0 else None


def git_base_guids(rev: str) -> dict[str, str]:
    """一次 git grep 拿到 base 版本所有 .meta 的 guid,避免逐个 git show。"""
    proc = subprocess.run(
        ["git", "grep", "-n", "-E", "^guid: [^ \r]+", rev, "--", "Assets"],
        cwd=ROOT, capture_output=True, text=True,
    )
    out: dict[str, str] = {}
    for line in proc.stdout.splitlines():
        # 带 rev 时 git grep 输出 <rev>:<path>:<行号>:<内容>,按冒号切前三段即可
        parts = line.split(":", 3)
        if len(parts) != 4:
            continue
        path, content = parts[1], parts[3]
        if not path.endswith(".meta"):
            continue
        match = re.match(r"guid:\s*(\S+)", content)
        if match:
            out[path] = match.group(1)
    return out


def guid_of_meta(raw: bytes) -> str:
    match = META_GUID.search(raw.decode("utf-8", errors="surrogateescape"))
    return match.group(1).strip() if match else ""


def synthetic_guid(repo_path: str) -> str:
    """给没有真实来源的资产生成一个稳定(可重复运行)的 guid。"""
    return hashlib.md5(("ab-tuanjie-migration:" + repo_path).encode("utf-8")).hexdigest()


def load_dump(path: Path) -> dict[str, str]:
    mapping: dict[str, str] = {}
    seen: dict[str, str] = {}
    for line in path.read_text(encoding="utf-8").splitlines():
        if not line.strip():
            continue
        parts = line.split("\t")
        if len(parts) != 2:
            print(f"  ! GuidDump 行格式异常,忽略: {line[:80]}")
            continue
        asset_path, guid = parts[0].strip().replace("\\", "/"), parts[1].strip().lower()
        if not HEX32.match(guid):
            print(f"  ! GuidDump 中 guid 非法,忽略: {asset_path} -> {guid}")
            continue
        if guid in seen and seen[guid] != asset_path:
            print(f"  ! GuidDump 中 guid 重复: {asset_path} 与 {seen[guid]} 都是 {guid}")
            continue
        seen[guid] = asset_path
        mapping[asset_path] = guid
    return mapping


def all_metas() -> list[Path]:
    return sorted(p for p in ASSETS.rglob("*.meta")
                  if p.is_file() and not (SKIP_DIR_NAMES & {d.lower() for d in p.parts}))


def yaml_assets() -> list[Path]:
    out = []
    for p in ASSETS.rglob("*"):
        if not p.is_file():
            continue
        if SKIP_DIR_NAMES & {d.lower() for d in p.parts}:
            continue
        if p.suffix.lower() not in YAML_EXTS or p.name.endswith(".meta"):
            continue
        out.append(p)
    return sorted(out)


def rewrite_files(paths: list[Path], table: dict[str, str], fix_tags: bool, apply: bool,
                  only_if_token: bool) -> tuple[int, int]:
    """把 table 里的 old -> new 全量替换掉;返回 (改动文件数, 替换次数)。"""
    if not table and not fix_tags:
        return 0, 0
    pattern = None
    if table:
        keys = sorted(table, key=len, reverse=True)
        pattern = re.compile("|".join(re.escape(k) for k in keys))
    changed = hits = 0
    for path in paths:
        raw = read_bytes(path)
        if is_binary(raw):
            print(f"  ! 跳过二进制文件: {rel(path)}")
            continue
        text = text_of(raw)
        new_text, n = (text, 0)
        if pattern is not None:
            new_text, n = pattern.subn(lambda m: table[m.group(0)], new_text)
        if fix_tags:
            new_text, tn = YOUSANDI_TAG.subn(UNITY_TAG, new_text)
            n += tn
        if new_text != text and (n > 0 or not only_if_token):
            changed += 1
            hits += n
            if apply:
                path.write_bytes(bytes_of(new_text))
    return changed, hits


def main() -> int:
    ap = argparse.ArgumentParser(description="Tuanjie -> Unity 元数据修复")
    ap.add_argument("--apply", action="store_true", help="真正写盘(默认只试运行)")
    ap.add_argument("--dump", default="GuidDump.tsv", help="Tuanjie 导出的路径->guid 对照表")
    ap.add_argument("--base", default="HEAD~1",
                    help="meta 正文被截断时从哪个版本恢复(应为 f99ece3 之前的提交)")
    ap.add_argument("--no-tags", action="store_true", help="不改写 YAML 头的 yousandi 命名空间(默认改写为 unity3d.com)")
    ap.add_argument("--trust-dump", action="store_true",
                    help="即使 meta 已是合法 hex,也以 dump 的值为准(会同步改引用)")
    ap.add_argument("--purge-recovery", action="store_true",
                    help="删除 Assets/_Recovery(Tuanjie 崩溃自动存档,二进制,会让 Unity 报 YAML 解析错误)")
    args = ap.parse_args()

    mode = "APPLY" if args.apply else "DRY-RUN"
    print(f"== Tuanjie -> Unity 元数据修复 [{mode}] ==")
    print(f"   base 版本: {args.base}   对照表: {args.dump}")

    dump_path = ROOT / args.dump
    dump = load_dump(dump_path) if dump_path.exists() else {}
    if not dump:
        print(f"   ! 没有找到可用的 {args.dump}:只做「截断正文恢复 / 目录 meta / TAG / 非法 guid 兜底」,"
              f"引用仍然会断,请先在 Tuanjie 里导出对照表再跑一次。")

    base_guids = git_base_guids(args.base)
    print(f"   从 {args.base} 读到 {len(base_guids)} 个 meta 的历史 guid")
    metas = all_metas()

    # ---- 1) 先恢复被截断的 meta 正文(只对这些文件做 git show)--------------------
    restored_body = 0
    for meta in metas:
        body = [line for line in text_of(read_bytes(meta)).splitlines() if line.strip()]
        if len(body) > 4:
            continue
        old_raw = git_show(args.base, rel(meta))
        if old_raw is None:
            continue
        old_lines = [line for line in text_of(old_raw).splitlines() if line.strip()]
        if len(old_lines) <= len(body):
            continue
        if args.apply:
            meta.write_bytes(old_raw)
        restored_body += 1
    print(f"\n[1] 恢复被截断的 meta 正文:{restored_body} 个(取自 {args.base})")

    # ---- 2) 决定每个 meta 的目标 guid -------------------------------------------
    table: dict[str, str] = {}       # old token -> new guid
    invalid_without_dump = 0
    conflicts = []
    target_guid: dict[Path, str] = {}

    for meta in metas:
        asset_path = rel(meta)[:-5]
        raw = read_bytes(meta)
        current = guid_of_meta(raw)
        base = base_guids.get(rel(meta))
        want = dump.get(asset_path)
        if want is None:
            if HEX32.match(current):
                target_guid[meta] = current
                continue
            want = synthetic_guid(asset_path)      # 兜底:造一个稳定 guid
            invalid_without_dump += 1
        elif HEX32.match(current) and want != current and not args.trust_dump:
            # base 是 base64 的话,当前这个 hex 必然是上次转换随手生成的假值,应当按对照表纠正;
            # base 本来就是 hex 却和对照表不一致,才属于真异常(资产被移动过等),默认不动。
            if not (base and not HEX32.match(base)):
                conflicts.append((asset_path, current, want, base or ""))
                target_guid[meta] = current
                continue
        target_guid[meta] = want
        if current and current != want:
            table[current] = want

    print(f"[2] meta guid:共 {len(metas)} 个,需要改写 {len(table)} 个"
          f"(其中 {invalid_without_dump} 个因缺少对照表而新生成)")
    for asset_path, current, want, base in conflicts[:10]:
        print(f"  ? 忽略 dump 值 {asset_path}: 当前 {current} / dump {want} / base {base[:20]}"
              f"(确认无误再加 --trust-dump)")
    if len(conflicts) > 10:
        print(f"  ? 其余 {len(conflicts) - 10} 条同类冲突同理")

    # ---- 3) 补上"转换前"的历史 guid 形式(清理 YAML 里可能残留的 base64 引用) ----
    base_tokens = 0
    for meta in metas:
        want = target_guid.get(meta)
        if want is None:
            continue
        old = base_guids.get(rel(meta))
        if old and old != want and old not in table:
            table[old] = want
            base_tokens += 1
    print(f"[3] 从 {args.base} 追加历史 guid 形式 {base_tokens} 条(清理 YAML 里残留的 base64 引用)")

    # ---- 4) 写 guid 到 meta,并全局替换引用 --------------------------------------
    meta_changed = 0
    for meta in metas:
        want = target_guid[meta]
        text = text_of(read_bytes(meta))
        if META_GUID.search(text):
            new_text = META_GUID.sub(lambda m: "guid: " + want + m.group(2), text, count=1)
        else:
            new_text = "fileFormatVersion: 2\nguid: " + want + "\n" + text
        if not new_text.endswith("\n"):
            new_text += "\n"
        if new_text != text:
            meta_changed += 1
            if args.apply:
                meta.write_bytes(bytes_of(new_text))
    print(f"[4] 改写 meta 的 guid 行:{meta_changed} 个")

    targets = yaml_assets()
    refs_changed, ref_hits = rewrite_files(targets, table, not args.no_tags, args.apply, True)
    ps_changed, ps_hits = rewrite_files(sorted(PROJECT_SETTINGS.glob("*.asset")),
                                        table, not args.no_tags, args.apply, False)
    print(f"[5] 引用改写:YAML 资产 {refs_changed} 个文件 / {ref_hits} 处,"
          f"ProjectSettings {ps_changed} 个文件 / {ps_hits} 处")

    # ---- 5) 目录 meta 补齐 ------------------------------------------------------
    missing_dirs = []
    for d in sorted(ASSETS.rglob("*")):
        if not d.is_dir():
            continue
        if SKIP_DIR_NAMES & {p.lower() for p in d.parts}:
            continue
        side = d.with_name(d.name + ".meta")
        if side.exists():
            continue
        missing_dirs.append(d)
        repo_path = rel(d)
        guid = dump.get(repo_path) or synthetic_guid(repo_path)
        if args.apply:
            side.write_text(FOLDER_META_TEMPLATE.format(guid=guid), encoding="utf-8", newline="\n")
    print(f"[6] 缺失的目录 meta:{len(missing_dirs)} 个")
    for d in missing_dirs[:10]:
        print(f"     + {rel(d)}.meta")

    # ---- 6) 大小写撞名的孤儿 meta ------------------------------------------------
    orphans = []
    for meta in all_metas():
        asset = meta.with_name(meta.name[:-5])
        if asset.exists():
            continue
        twins = [p for p in asset.parent.iterdir() if p.name.lower() == asset.name.lower()]
        orphans.append((rel(meta), [rel(p) for p in twins]))
    print(f"[7] 孤儿 meta(.meta 有、资产没有):{len(orphans)} 个")
    for path, twins in orphans[:10]:
        hint = f"  -> 大小写撞名: {twins}" if twins else ""
        print(f"     ! {path}{hint}")

    if args.purge_recovery:
        rec = ASSETS / "_Recovery"
        if rec.exists():
            print(f"[8] 删除 {rel(rec)}(Tuanjie 崩溃自动存档,二进制)")
            if args.apply:
                for p in sorted(rec.rglob("*"), reverse=True):
                    p.unlink()
                rec.rmdir()

    # ---- 7) 复核 ---------------------------------------------------------------
    print("\n== 复核 ==")
    metas = all_metas()
    bad = [m for m in metas if not HEX32.match(guid_of_meta(read_bytes(m)))]
    guids: dict[str, list[str]] = {}
    for m in metas:
        guids.setdefault(guid_of_meta(read_bytes(m)), []).append(rel(m))
    dupes = {g: v for g, v in guids.items() if len(v) > 1 and g}
    live = {g for g in guids if HEX32.match(g)}
    dangling: dict[str, int] = {}
    for path in yaml_assets():
        raw = read_bytes(path)
        if is_binary(raw):
            continue
        for match in re.finditer(r"guid: ([0-9a-f]{32})", text_of(raw)):
            if match.group(1) not in live:
                dangling[match.group(1)] = dangling.get(match.group(1), 0) + 1
    tags = 0
    for path in yaml_assets() + sorted(PROJECT_SETTINGS.glob("*.asset")):
        raw = read_bytes(path)
        if b"yousandi" in raw:
            tags += 1
    print(f"  非法 guid 的 meta:{len(bad)}")
    for m in bad[:10]:
        print(f"     ! {rel(m)}")
    print(f"  guid 重复:{len(dupes)} 组")
    for g, v in list(dupes.items())[:5]:
        print(f"     ! {g}: {v}")
    print(f"  解析不到的十六进制引用:{len(dangling)} 个 / {sum(dangling.values())} 处"
          f"(其中包含 Packages 里的包资产 guid,只有建好 Library 才能判定;"
          f" 若数量仍高说明对照表没到位)")
    print(f"  仍带 yousandi 标签的文件:{tags} 个")
    print(f"\n{'已写入。删除 Library/Temp/Obj 后用 Unity 6 重开工程。' if args.apply else '试运行结束,加 --apply 才真正写入。'}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
