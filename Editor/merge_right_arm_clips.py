"""Replace only the installed M135 Hands clip payloads. Preserve asset IDs."""

import argparse
from pathlib import Path
import UnityPy

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("work_dir", type=Path, nargs="?", default=Path("right-arm-bake"))
ROOT = parser.parse_args().work_dir.resolve()
original = UnityPy.load(str(ROOT / "before.bundle"))
replacement = UnityPy.load(str(ROOT / "compiled/right_arm_clips.bundle"))
matches = {
    clip.peek_name(): clip
    for clip in replacement.objects
    if clip.type.name == "AnimationClip"
}
expected = {
    line.split("\t")[0] for line in (ROOT / "clips.tsv").read_text().splitlines()
}
assert set(matches) == expected and "ppsh41_look" in matches
changes = {}
for old in original.objects:
    if old.type.name != "AnimationClip" or old.peek_name() not in matches:
        continue
    name = old.peek_name()
    base = old.read_typetree()
    baked = matches[name].read_typetree()
    assert set(base) == set(baked), name
    assert not base["m_PPtrCurves"] and not baked["m_PPtrCurves"], name
    assert not baked["m_ClipBindingConstant"]["pptrCurveMapping"], name
    assert (
        abs(base["m_MuscleClip"]["m_StopTime"] - baked["m_MuscleClip"]["m_StopTime"])
        < 0.0006
    ), name
    baked["m_Events"] = base["m_Events"]
    assert name not in changes and baked != base, name
    old.save_typetree(baked)
    changes[name] = old.path_id
assert set(changes) == expected
container = next(iter(original.files.values()))
(ROOT / "after.bundle").write_bytes(container.save(packer="lz4"))

baseline = UnityPy.load(str(ROOT / "before.bundle"))
installed = UnityPy.load(str(ROOT / "after.bundle"))
baseline_objects = {obj.path_id: obj for obj in baseline.objects}
installed_objects = {obj.path_id: obj for obj in installed.objects}
assert baseline_objects.keys() == installed_objects.keys()
modified = {
    pid
    for pid, obj in installed_objects.items()
    if obj.get_raw_data() != baseline_objects[pid].get_raw_data()
}
assert modified == set(changes.values()), (len(modified), len(changes))
print(
    f"{len(changes)} Hands clips updated; all {len(baseline_objects) - len(modified)} other objects byte-identical."
)
