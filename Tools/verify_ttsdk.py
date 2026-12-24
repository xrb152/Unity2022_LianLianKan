# -*- coding: utf-8 -*-
"""
抖音小游戏导出后自检：
1) 包体大小（主包 / 总包，对齐抖音 4MB / 20MB 限制）
2) 真 TTSDK 是否生效：解压 data 里的 global-metadata，检查占位层的字符串是否还在
3) 关键配置（game.json 方向、AppId、广告位）

用法：python Tools/verify_ttsdk.py
"""
import glob
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PKG = os.path.join(ROOT, "tt-minigame", "tt-minigame")

MOCK_MARK = "TTSDK占位层".encode("utf-8")   # 只在 Assets/Compatibility/TTSDKMock.cs 里出现
LIMIT_MAIN = 4 * 1024 * 1024
LIMIT_TOTAL = 20 * 1024 * 1024


def human(n):
    return "%.2f MB" % (n / 1048576.0)


def walk_files(base):
    out = []
    for d, _, fs in os.walk(base):
        for f in fs:
            p = os.path.join(d, f)
            if os.path.isfile(p):
                out.append((p, os.path.getsize(p)))
    return out


def decompress_any(path):
    data = open(path, "rb").read()
    if path.endswith(".br"):
        try:
            import brotli
        except ImportError:
            print("  !! 缺少 brotli 模块，跳过内容检查：python -m pip install brotli")
            return None
        return brotli.decompress(data)
    if path.endswith(".gz"):
        import gzip
        return gzip.decompress(data)
    return data


def main():
    if not os.path.isdir(PKG):
        print("未找到产物目录:", PKG)
        return 1

    print("=" * 62)
    print("产物目录:", PKG)

    files = walk_files(PKG)
    total = sum(s for _, s in files)
    sub_dirs = {}
    for p, s in files:
        rel = os.path.relpath(p, PKG)
        top = rel.split(os.sep)[0] if os.sep in rel else "(根目录)"
        sub_dirs[top] = sub_dirs.get(top, 0) + s

    print("\n[体积]")
    for k, v in sorted(sub_dirs.items(), key=lambda kv: -kv[1]):
        print("  %-16s %s" % (k, human(v)))
    print("  %-16s %s" % ("合计", human(total)))
    main_pkg = sub_dirs.get("(根目录)", 0) + sub_dirs.get("images", 0) + sub_dirs.get("game.js", 0)
    print("  主包（根目录文件）约 %s，限制 %s" % (human(main_pkg), human(LIMIT_MAIN)))
    print("  总包 %s，限制 %s  ->  %s" % (
        human(total), human(LIMIT_TOTAL), "达标" if total <= LIMIT_TOTAL else "超限"))

    print("\n[SDK]")
    datas = sorted(glob.glob(os.path.join(PKG, "data-package", "*.data*")))
    if not datas:
        print("  未找到 data-package/*.data*，无法检查")
    for p in datas:
        raw = decompress_any(p)
        if raw is None:
            continue
        hit = raw.count(MOCK_MARK)
        print("  %s -> 解压 %s" % (os.path.basename(p), human(len(raw))))
        print("  占位层标记 TTSDK占位层 出现 %d 次  =>  %s" % (
            hit, "mock 仍在生效（真 SDK 未接入）" if hit else "mock 已排除（真 SDK 生效）"))

    print("\n[配置]")
    gj = os.path.join(PKG, "game.json")
    if os.path.exists(gj):
        cfg = json.load(open(gj, encoding="utf-8"))
        print("  game.json deviceOrientation =", cfg.get("deviceOrientation"))
    pc = os.path.join(PKG, "project.config.json")
    if os.path.exists(pc):
        cfg = json.load(open(pc, encoding="utf-8"))
        print("  project.config.json appid =", cfg.get("appid"), "| projectname =", cfg.get("projectname"))
    print("=" * 62)
    return 0


if __name__ == "__main__":
    sys.exit(main())
