"""Build the released BDT sources with an export-only wiki provider, never the active checkout."""
from io import BytesIO
from pathlib import Path
from zipfile import ZipFile
import hashlib
import json
import re
import shutil
import subprocess

from catalog import FEATURES, OPTIONS

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
MOD, VERSION = "DesignerToolkit", "0.18.0"
RELEASE = "a82b89ffb68f4cd5735c2e33bec227ed0535ce0e"
HELPERS = "3d9aef9763bfd749dfc8e2f902e9ddd37f8407eb"
PACKAGE = "11032167f78f636beb8ebe348da29bb65567efa4de39254e6b0a0047c06a2037"
OUT = ROOT / "artifacts" / "wiki" / VERSION
SOURCE = OUT / "source"
STAGE = OUT / MOD
LANGS = dict(zip("en sv de es fr it pt_BR ru zh_Hans".split(),
                 "en-US sv-SE de-DE es-ES fr-FR it-IT pt-BR ru-RU zh-CN".split()))


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def dump(path, obj):
    path.write_text(json.dumps(obj, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def extract(repo, commit, dest, files):
    data = subprocess.check_output(["git", "archive", "--format=zip", commit, *files], cwd=repo)
    with ZipFile(BytesIO(data)) as archive:
        archive.extractall(dest)


def generate():
    src = SOURCE / "src"
    mod = src / "BDT.Mod.cs"
    cs = mod.read_text(encoding="utf-8-sig")
    startup = "        InitializeNewGameOptions(resolver, gameWasLoaded);"
    hook = '        m_harmony = new Harmony("DesignerToolkit");'
    if cs.count(hook) != 1 or cs.count(startup) != 1:
        raise ValueError("Check mod startup and prototype registration")
    # The export runs on a fresh game. Do not pause it or request an initial save.
    # Multiple locale databases share one set of Harmony patches.
    cs = cs.replace(startup, "").replace(hook, '        if (Harmony.HasAnyPatches("DesignerToolkit")) return;\n' + hook)
    mod.write_text(cs, encoding="utf-8")

    catalog = (src / "BDT.Localization.cs").read_text(encoding="utf-8-sig")
    names = dict(re.findall(r'LocStr\s+(\w+)\s*=\s*Loc.Str\(\s*"DesignerToolkit\.(\w+)"', catalog))
    data = {l: dict(read(SOURCE / "translations" / f"{l}.json")) for l in LANGS}
    additions = {}
    for line in (HERE / "text.txt").read_text(encoding="utf-8").splitlines():
        if line.startswith("#") or not line.strip():
            continue
        key, *strings = line.split("|")
        if len(strings) != len(LANGS) or not all(strings) or key in additions:
            raise ValueError("Check article translations for " + key)
        additions[key] = dict(zip(LANGS, strings))

    def local(lang, key):
        return additions[key][lang] if key in additions else data[lang][MOD + "." + key]

    expected = {lang: {} for lang in LANGS}
    definitions = []
    fields = {}

    def localized(strings):
        # Deduplicate identical display values, with one stable translation key per group.
        vals = tuple(strings[l] for l in LANGS)
        if not all(vals) or any(re.search(r"\{\d+\}", x) for x in vals):
            raise ValueError(vals)
        if vals not in fields:
            var = "Text" + str(len(fields))
            fields[vals] = var
            key = MOD + ".Wiki_" + var
            definitions.append(f'    private static readonly LocStr {var} = Loc.Str("{key}", '
                               + json.dumps(vals[0], ensure_ascii=False) + ', "BDT wiki");')
            for lang in LANGS:
                data[lang][key] = strings[lang]
        return fields[vals]

    def values(item, field):
        return localized({l: expected[l][item][field] for l in LANGS})

    # Read the declared defaults, never Current, Preferred, player JSON or save state.
    prefs = (src / "BDT.Preferences.cs").read_text(encoding="utf-8-sig")
    nudges = dict(re.findall(r"(Default(?:Shift|Ctrl)Step) = (\d+)", prefs))
    pattern = (r'new\(Scope\.(\w+), "(\w+)", "\w+", ([^,]+),\s*'
               r'L\.\w+, L\.(\w+), L\.(\w+),')
    rows = re.findall(pattern, prefs)
    if len(rows) != prefs.count("new(Scope.") or len(rows) != 42:
        raise ValueError(f"Review setting declarations ({len(rows)})")
    scopes = dict(Player="PreferencePlayer", World="PreferenceWorld",
                  Startup="PreferenceSettingsStartupHeading", Device="Device")
    settings, methods = set(), []
    for scope, key, factory, label, tip in [("Device", "cloudSync", "true", "CloudSync", "CloudSyncTip"), *rows]:
        item = MOD + ".Setting_" + key
        if key in settings:
            raise ValueError(key)
        settings.add(key)
        factory = nudges.get(factory, factory)
        display = {"true": "PreferenceOn", "false": "PreferenceOff"}.get(factory)
        if key in OPTIONS:
            ordinal, display = OPTIONS[key]
            if factory != ordinal:
                raise ValueError("Review option for " + key)
        for l in LANGS:
            value = local(l, display) if display else str(json.loads(factory))
            # Rich-text tags are stripped from descriptions by CoI but survive in custom fields.
            description = re.sub(r"</?color(?:=#[0-9a-fA-F]{6,8})?>", "", local(l, names[tip]))
            expected[l][item] = dict(name=local(l, names[label]), description=description,
                                     settingDescription=description, factoryDefault=value, scope=local(l, scopes[scope]))
        args = ", ".join(values(item, f) for f in ("name", "description", "factoryDefault", "scope"))
        methods.append(f'        yield return new Setting("{item}", {args});')

    # Make the shortcut IDs and chords independently checkable against the native keyBinding rows.
    registry = (src / "BDT.HotkeysRegistry.cs").read_text(encoding="utf-8-sig")
    chords = {}
    for action, args in re.findall(r'ModKeybind\("Bdt_(\w+)"[^\n]*\n[^\n]*?FromPrimary\(([^)]*)\)', registry):
        chords[action] = re.findall(r'(?:KeyCode|KbModifiers)\.(\w+)', args)
    if len(chords) != registry.count("ModKeybind(") or len(chords) != 22:
        raise ValueError("Review key bindings")
    dump(OUT / "chords.json", chords)
    used, assigned = set(), set()
    features = []

    def ids(values):
        return "new string[] { " + ", ".join(map(json.dumps, values)) + " }"

    for key, title, tips, related, shortcuts in FEATURES:
        item = MOD + ".Feature_" + key
        if item in expected["en"]:
            raise ValueError(item)
        refs = [MOD + ".Setting_" + k for k in related.split()]
        keys = [MOD + ".Keybinding_Bdt_" + k for k in shortcuts.split()]
        used.update(related.split())
        assigned.update(shortcuts.split())
        for l in LANGS:
            name = local(l, title).replace("{0}", "").strip().rstrip(":：").strip()
            parts = [local(l, k) for k in tips.split()]
            if key == "Nudge":
                parts[0] = parts[0].format(nudges["DefaultShiftStep"], nudges["DefaultCtrlStep"])
            if key in ("Ruler", "Pillars") and not parts[0].endswith((".", "。")):
                parts[0] += "。" if l == "zh_Hans" else "."
            expected[l][item] = dict(name=name, description=" ".join(parts), settings=refs, shortcuts=keys)
        args = ", ".join([values(item, "name"), values(item, "description"), ids(refs), ids(keys)])
        features.append(f'        yield return new Feature("{item}", {args});')
    if used != settings or assigned != set(chords):
        raise ValueError((used ^ settings, assigned ^ set(chords)))
    for l in LANGS:
        dump(SOURCE / "translations" / f"{l}.json", list(data[l].items()))
        for action in chords:
            prefix = MOD + ".Kb_Bdt_" + action + "__"
            expected[l][MOD + ".Keybinding_Bdt_" + action] = dict(
                name=data[l][prefix + "label"], description=data[l][prefix + "tooltip"])
    dump(OUT / "expected.json", expected)
    code = ["using System.Collections.Generic;", "using Mafi.Localization;", "namespace CoIDesignerToolkit;",
            "internal sealed partial class BdtWikiProvider", "{", *definitions,
            "    private static IEnumerable<Setting> Settings()", "    {", *methods, "    }",
            "    private static IEnumerable<Feature> Features()", "    {", *features, "    }", "}"]
    (src / "BdtWikiCatalog.cs").write_text("\n".join(code) + "\n", encoding="utf-8")
    shutil.copyfile(HERE / "BdtWikiProvider.cs", src / "BdtWikiProvider.cs")
    print(f"Wiki catalog: {len(features)} features, {len(settings)} settings, {len(chords)} shortcuts")


def main():
    archive = ROOT / f"{MOD}-{VERSION}.zip"
    if hashlib.sha256(archive.read_bytes()).hexdigest() != PACKAGE:
        raise ValueError("Review the package and corresponding source commits")
    OUT.mkdir(parents=True, exist_ok=True)
    extract(ROOT, RELEASE, SOURCE, ["src", "translations", "manifest.json", "config.json", MOD + ".csproj"])
    helper = Path("external/CoI_AutoHelpers")
    extract(ROOT / helper, HELPERS, SOURCE / helper, ["src", "build"])
    with ZipFile(archive) as z:
        z.extractall(OUT / "package")
    original, = (OUT / "package").rglob("manifest.json")
    manifest = read(original)
    if manifest["id"] != MOD or manifest["version"] != VERSION or manifest != read(SOURCE / "manifest.json"):
        raise ValueError("Wrong BDT package")
    for lang in LANGS:
        path = Path("translations") / f"{lang}.json"
        if dict(read(original.parent / path)) != dict(read(SOURCE / path)):
            raise ValueError(f"{lang} translations differ from release")
    generate()
    subprocess.run(["dotnet", "build", MOD + ".csproj", "-c", "Debug", "-p:SkipModDeployment=true",
                    "-p:NuGetAudit=false", "-v:q"], cwd=SOURCE, check=True)
    shutil.copytree(original.parent, STAGE, dirs_exist_ok=True)
    shutil.copyfile(SOURCE / "bin/Debug/net48" / (MOD + ".dll"), STAGE / (MOD + ".dll"))
    for lang in LANGS:
        path = Path("translations") / f"{lang}.json"
        shutil.copyfile(SOURCE / path, STAGE / path)
    print(STAGE)


if __name__ == "__main__":
    main()
