"""Focused flat-color geometry review; does not emulate native Valheim assets."""
from pathlib import Path
import math
import argparse
from PIL import Image, ImageDraw

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--only',action='append',help='Render only the named review PNG; repeat for multiple views')
args=parser.parse_args()

script = Path(__file__).with_name("render_nomad.py")
scope = {"__file__": str(script)}
exec(script.read_text().split("load('scene.json')")[0], scope)
root, load, render, font = (scope[k] for k in ("root", "load", "render", "font"))

views = [
    ("scene.json", "review-rear-joints.png", "Fitted rear wall returns", 0, .10, 5.9, [0, 2.75, 2.60]),
    ("scene.json", "review-rear-underside.png", "Rear returns below the cargo bed", .34, -.17, 6.0, [0, 2.35, 2.50]),
    ("scene.json", "review-interior-finish.png", "Longer boarded bed platform and wider rear passage", -.19, 1.08, 7.2, [0, 2.65, .25]),
    ("scene-banner.json", "review-rear-roll.png", "Full roll with compressed rope seats", .35, .17, 5.3, [0, 4.55, 3.40]),
    ("scene-tarp.json", "review-roof-finish.png", "Preserved roof and restored front skin", 2.17, .44, 10.0, [0, 3.70, -.7]),
    ("scene-tarp.json", "review-rear-finish.png", "Covered rear entry", 0, .10, 10.8, [0, 2.8, .65]),
]
for scene, name, title, yaw, pitch, distance, target in views:
    if args.only and name not in args.only:continue
    load(scene)
    scope["parts"] = [part for part in scope["parts"] if not part[0].startswith(("Avatar ", "Native spice-rack hanging preview "))]
    image = render(840, 700, yaw, pitch, distance, target)
    draw = ImageDraw.Draw(image)
    draw.text((18, 16), title, font=font, fill=(30, 38, 25))
    draw.text((18, 670), "Geometry preview only. Native materials, props and lighting require Valheim.", font=font, fill=(55, 60, 52))
    image.save(root / "preview" / name)
    print("Rendered", name, flush=True)
