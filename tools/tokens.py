"""Generate platform files from docs/ui/tokens.json and check its contrast pairs.

    python3 -I tokens.py docs/ui/tokens.json [--dark docs/ui/tokens.dark.json]
        [--css src/lib/styles/tokens.css] [--mockup-css docs/ui/tokens.css]
        [--dart lib/theme/tokens.dart] [--check] [--verify]

Input is the W3C design tokens format: groups of {"$value", "$type"}, where a group's
$type is inherited and "{a.b}" is an alias. The dark file overrides existing tokens.
Contrast pairs live in "$extensions": {"contrast": [[fg, bg, "text"|"large"|"ui"]]}.

Outputs:
- CSS: a Tailwind v4 `@theme` block (variable = token path joined with "-", so name
  top-level groups after Tailwind's namespaces: color, font, text, spacing, radius,
  shadow, ease...), plus dark overrides under prefers-color-scheme and data-theme.
- Mockup CSS: the same variables on :root, for the static HTML mockups.
- Dart: `AppTokens` / `AppTokensDark` constants (dimensions in logical px, 1rem = 16).
--verify regenerates the outputs in memory and compares them with the files on disk
instead of writing them; CI runs it so the generated files can't go stale.
Exit codes: 0 ok, 1 a contrast pair fails, 2 invalid tokens, 3 (--verify) an output
is stale or missing.
"""
import argparse
import json
import re
import sys

ALIAS = re.compile(r"^\{([^{}]+)\}$")
MIN_RATIO = {"text": 4.5, "large": 3.0, "ui": 3.0}


class TokenError(Exception):
    pass


def flatten(tree, path=(), inherited=None, out=None):
    out = {} if out is None else out
    group_type = tree.get("$type", inherited)
    for key, node in tree.items():
        if key.startswith("$") or not isinstance(node, dict):
            continue
        p = path + (key,)
        if "$value" in node:
            t = node.get("$type", group_type)
            out[".".join(p)] = {"type": t, "value": node["$value"]}
        else:
            flatten(node, p, group_type, out)
    return out


def load(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def resolve(tokens, name, seen=()):
    if name not in tokens:
        raise TokenError(f"unknown alias {{{name}}}" + (f" in {seen[-1]}" if seen else ""))
    if name in seen:
        raise TokenError("circular alias: " + " -> ".join(seen + (name,)))
    v = tokens[name]["value"]
    m = ALIAS.match(v) if isinstance(v, str) else None
    return resolve(tokens, m.group(1), seen + (name,)) if m else v


def alias_of(value):
    m = ALIAS.match(value) if isinstance(value, str) else None
    return m.group(1) if m else None


def validate(tokens, base=None):
    for name, tok in tokens.items():
        if base is not None and name not in base:
            raise TokenError(f"dark override for {name}, which is not in the base tokens")
        if tok["type"] is None and not (base and base[name]["type"]):
            raise TokenError(f"{name} has no $type (set it on the token or its group)")
        if base is not None:
            tok["type"] = tok["type"] or base[name]["type"]
    merged = {**(base or {}), **tokens}
    for name in tokens:
        resolve(merged, name)


# --- values ---------------------------------------------------------------
def hex_of(v):
    if isinstance(v, dict):
        v = v.get("hex") or ""
    v = v.strip().lower()
    if not re.fullmatch(r"#([0-9a-f]{3}|[0-9a-f]{6}|[0-9a-f]{8})", v):
        raise TokenError(f"not a hex colour: {v!r}")
    if len(v) == 4:
        v = "#" + "".join(c * 2 for c in v[1:])
    return v


def dim(v):
    """-> (number, unit)"""
    if isinstance(v, dict):
        return float(v["value"]), v["unit"]
    m = re.fullmatch(r"(-?[\d.]+)(px|rem)", str(v).strip())
    if not m:
        raise TokenError(f"not a px/rem dimension: {v!r}")
    return float(m.group(1)), m.group(2)


def ms(v):
    if isinstance(v, dict):
        return float(v["value"]) * (1000 if v["unit"] == "s" else 1)
    m = re.fullmatch(r"([\d.]+)(ms|s)", str(v).strip())
    if not m:
        raise TokenError(f"not a duration: {v!r}")
    return float(m.group(1)) * (1000 if m.group(2) == "s" else 1)


def num(x):
    return f"{x:g}" if float(x) != int(x) else str(int(x))


def css_value(t, v):
    if t == "color":
        return hex_of(v)
    if t == "dimension":
        n, u = dim(v)
        return f"{num(n)}{u}"
    if t == "fontFamily":
        names = v if isinstance(v, list) else [v]
        return ", ".join(f'"{n}"' if " " in n else n for n in names)
    if t == "duration":
        return f"{num(ms(v))}ms"
    if t == "cubicBezier":
        return "cubic-bezier(" + ", ".join(f"{float(x):.1f}" if float(x) == int(x) else str(x) for x in v) + ")"
    if t == "shadow":
        layers = v if isinstance(v, list) else [v]
        return ", ".join(" ".join(css_value("dimension", s[k]) for k in ("offsetX", "offsetY", "blur", "spread"))
                         + " " + hex_of(s["color"]) for s in layers)
    if t in ("fontWeight", "number"):
        return num(v)
    raise TokenError(f"unsupported $type {t!r}")


def css_name(name):
    return "--" + name.replace(".", "-")


def css_lines(tokens):
    out = []
    for name, tok in tokens.items():
        a = alias_of(tok["value"])
        val = f"var({css_name(a)})" if a else css_value(tok["type"], tok["value"])
        out.append(f"  {css_name(name)}: {val};")
    return out


def to_css(base, dark, block="@theme"):
    lines = ["/* Generated by tokens.py from docs/ui/tokens.json. Do not edit. */",
             f"{block} {{", *css_lines(base), "}"]
    if dark:
        body = [ln.replace("  ", "    ", 1) for ln in css_lines(dark)]
        lines += ["", "@media (prefers-color-scheme: dark) {", '  :root:not([data-theme="light"]) {',
                  *body, "  }", "}", ':root[data-theme="dark"] {', *[ln[2:] for ln in body], "}"]
    return "\n".join(lines) + "\n"


def dart_color(v):
    h = hex_of(v)[1:]
    argb = (h[6:8] if len(h) == 8 else "ff") + h[:6]
    return f"Color(0x{argb.upper()})"


def dart_px(v):
    n, u = dim(v)
    return float(n * 16 if u == "rem" else n)


def dart_value(t, v):
    if t == "color":
        return dart_color(v)
    if t == "dimension":
        return f"{dart_px(v)!r}"
    if t == "fontFamily":
        first = v[0] if isinstance(v, list) else v
        return "'" + first.replace("'", "\\'") + "'"
    if t == "duration":
        return f"Duration(milliseconds: {round(ms(v))})"
    if t == "cubicBezier":
        return "Cubic(" + ", ".join(f"{float(x)!r}" for x in v) + ")"
    if t == "fontWeight":
        return f"FontWeight.w{int(v)}"
    if t == "number":
        return f"{float(v)!r}"
    if t == "shadow":
        layers = v if isinstance(v, list) else [v]
        return "[" + ", ".join(
            f"BoxShadow(color: {dart_color(s['color'])}, offset: Offset({dart_px(s['offsetX'])!r}, "
            f"{dart_px(s['offsetY'])!r}), blurRadius: {dart_px(s['blur'])!r}, "
            f"spreadRadius: {dart_px(s.get('spread', '0px'))!r})" for s in layers) + "]"
    raise TokenError(f"unsupported $type {t!r}")


def dart_name(name):
    parts = re.split(r"[.\-_ ]+", name)
    return parts[0].lower() + "".join(p[:1].upper() + p[1:] for p in parts[1:])


def dart_class(cls, tokens, merged):
    lines = [f"abstract final class {cls} {{"]
    for name, tok in tokens.items():
        lines.append(f"  static const {dart_name(name)} = {dart_value(tok['type'], resolve(merged, name))};")
    return lines + ["}"]


def to_dart(base, dark):
    lines = ["// Generated by tokens.py from docs/ui/tokens.json. Do not edit.",
             "import 'package:flutter/animation.dart';",
             "import 'package:flutter/painting.dart';", "",
             *dart_class("AppTokens", base, base)]
    if dark:
        lines += ["", "/// Dark-mode overrides; fall back to [AppTokens] for anything not listed.",
                  *dart_class("AppTokensDark", dark, {**base, **dark})]
    return "\n".join(lines) + "\n"


# --- contrast -------------------------------------------------------------
def luminance(h):
    def ch(c):
        c = int(c, 16) / 255
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    h = hex_of(h)[1:7]
    r, g, b = (ch(h[i:i + 2]) for i in (0, 2, 4))
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def ratio(a, b):
    hi, lo = sorted((luminance(a), luminance(b)), reverse=True)
    return (hi + 0.05) / (lo + 0.05)


def check(pairs, modes):
    failures = []
    for mode, merged in modes:
        for fg, bg, kind in pairs:
            need = MIN_RATIO.get(kind)
            if need is None:
                raise TokenError(f"contrast kind must be text, large or ui, not {kind!r}")
            r = ratio(resolve(merged, fg), resolve(merged, bg))
            if r < need:
                failures.append(f"{mode}: {fg} on {bg} is {r:.2f}:1, needs {need}:1 ({kind})")
    return failures


def main(argv):
    ap = argparse.ArgumentParser()
    ap.add_argument("tokens")
    ap.add_argument("--dark")
    ap.add_argument("--css")
    ap.add_argument("--mockup-css")
    ap.add_argument("--dart")
    ap.add_argument("--check", action="store_true")
    ap.add_argument("--verify", action="store_true", help="compare outputs with disk instead of writing")
    a = ap.parse_args(argv)
    try:
        raw = load(a.tokens)
        base = flatten(raw)
        validate(base)
        dark = flatten(load(a.dark)) if a.dark else {}
        if dark:
            validate(dark, base)
        outputs = [(path, make()) for path, make in (
            (a.css, lambda: to_css(base, dark)),
            (a.mockup_css, lambda: to_css(base, dark, block=":root")),
            (a.dart, lambda: to_dart(base, dark))) if path]
        stale = []
        for path, text in outputs:
            if a.verify:
                try:
                    with open(path, encoding="utf-8") as f:
                        current = f.read()
                except FileNotFoundError:
                    current = None
                if current != text:
                    stale.append(f"{path}: {'missing' if current is None else 'differs from tokens.json'}")
            else:
                with open(path, "w", encoding="utf-8") as f:
                    f.write(text)
        if a.check:
            pairs = raw.get("$extensions", {}).get("contrast", [])
            modes = [("light", base)] + ([("dark", {**base, **dark})] if dark else [])
            failures = check(pairs, modes)
            for line in failures:
                print(line)
            if failures:
                return 1
            print(f"contrast ok: {len(pairs)} pair(s) x {len(modes)} mode(s)")
        if a.verify:
            for line in stale:
                print(f"stale: {line}")
            if stale:
                print("regenerate with the same command without --verify; never hand-edit generated files")
                return 3
            print(f"generated files up to date: {len(outputs)}")
    except (TokenError, KeyError, ValueError, OSError) as e:
        print(f"tokens.py: {e}", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
