"""Export the reviewed PixelLab illustrations through LibreSprite and bind catalog assets by ID."""
import argparse
import csv
import hashlib
import re
import struct
import subprocess
import uuid
import zlib
from pathlib import Path
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
RUNTIME = ROOT / "Assets/_Game/Resources/UI/UpgradePick"
CARDS = ROOT / "Assets/_Game/Resources/RunUpgrades"
EDITABLE = HERE / "Editable"

def chunk(kind, data):
    return struct.pack("<IH", len(data) + 6, kind) + data

def editable(path, layers):
    w,h=layers[0][1].size
    chunks=[]
    for i,(name,im) in enumerate(layers):
        label=name.encode()
        layer=struct.pack("<6HB",3,0,0,0,0,0,255)+bytes(3)+struct.pack("<H",len(label))+label
        cel=struct.pack("<HhhBH",i,0,0,255,2)+bytes(7)+struct.pack("<HH",w,h)+zlib.compress(im.tobytes())
        chunks.extend((chunk(0x2004,layer),chunk(0x2005,cel)))
    payload=b"".join(chunks)
    frame=struct.pack("<IHHHHI",16+len(payload),0xf1fa,len(chunks),100,0,0)+payload
    header=bytearray(128)
    struct.pack_into("<IHHHHHI",header,0,128+len(frame),0xa5e0,1,w,h,32,1)
    struct.pack_into("<H",header,18,100)
    header[36:38]=bytes([1,1])
    path.write_bytes(header+frame)

def clean(source,card):
    assert source.size==(64,64)
    im=Image.new("RGBA",source.size)
    for y in range(64):
        for x in range(64):
            r,g,b,a=source.getpixel((x,y))
            if a>=128: im.putpixel((x,y),(r,g,b,255))
    if card=="prototype_horrible_encore":
        # The flute calls a second cracked target. Keep the lead crystal dominant.
        d=ImageDraw.Draw(im)
        d.polygon([(13,38),(19,40),(20,45),(15,51),(10,48),(9,43)],fill="#211932")
        d.polygon([(13,40),(18,41),(16,45),(11,46),(11,43)],fill="#b987fa")
        d.polygon([(12,47),(16,45),(18,42),(18,46),(15,49)],fill="#7053ce")
        d.line([(14,40),(13,43),(15,44),(13,47)],fill="#383151")
    b=im.getbbox(); crop=im.crop(b); w,h=crop.size
    out=Image.new("RGBA",im.size)
    out.paste(crop,((64-w)//2,(64-h)//2))
    return out

def sprite_meta(p,template,border=0):
    guid=uuid.uuid5(uuid.NAMESPACE_URL,"DungeonMatcher/"+p.relative_to(ROOT).as_posix()).hex
    text=re.sub(r"(?m)^guid: \w+","guid: "+guid,template,count=1)
    text=re.sub(r"(?ms)^  internalIDToNameTable:.*?^  externalObjects:", "  internalIDToNameTable: []\n  externalObjects:", text)
    text=re.sub(r"(?ms)^    sprites:.*?^    outline:", "    sprites: []\n    outline:",text)
    text=re.sub(r"(?ms)^    nameFileIdTable:.*?^  mipmapLimitGroupName:", "    nameFileIdTable: {}\n  mipmapLimitGroupName:", text)
    text=re.sub(r"textureCompression: \d+", "textureCompression: 0", text)
    text=re.sub(r"(?m)^  spriteBorder: .*","  spriteBorder: {x: %d, y: %d, z: %d, w: %d}"%((border,)*4),text)
    clean_meta = "\n".join(line.rstrip() for line in text.splitlines()) + "\n"
    Path(str(p)+".meta").write_text(clean_meta,encoding="utf-8")
    return guid

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--libresprite",required=True)
    args=parser.parse_args()
    portraits=RUNTIME/"Portraits"
    portraits.mkdir(parents=True,exist_ok=True); EDITABLE.mkdir(exist_ok=True)
    template=(ROOT/"Assets/_Game/Resources/VFX/BombRefinement/FireHead/FireHead_00.png.meta").read_text()
    catalog=(CARDS/"PrototypeRunUpgradeCatalog.asset").read_text()
    rows=[]
    for definition in sorted(CARDS.glob("*.asset")):
        text=definition.read_text()
        field=re.search(r"(?m)^  upgradeId: (.+)$",text)
        if not field: continue
        assert re.search(r"guid: (\w+)",Path(str(definition)+".meta").read_text())[1] in catalog
        card=field[1]; raw=HERE/"PixelLab"/(card+".png")
        im=clean(Image.open(raw).convert("RGBA"),card)
        layers=[Image.new("RGBA",im.size),Image.new("RGBA",im.size)]
        for y in range(64):
            for x in range(64):
                pixel=im.getpixel((x,y))
                if pixel[3]: layers[int(max(pixel[:3])<56)].putpixel((x,y),pixel)
        src=EDITABLE/(card+".aseprite")
        editable(src,[("Pigments",layers[0]),("Dark contours",layers[1])])
        png=portraits/("CardArt_"+card+".png")
        subprocess.run([args.libresprite,"-b",str(src),"--save-as",str(png)],check=True,capture_output=True)
        exported=Image.open(png).convert("RGBA")
        assert im.tobytes()==exported.tobytes(),card
        guid=sprite_meta(png,template)
        value="  artwork: {fileID: 21300000, guid: "+guid+", type: 3}"
        text,n=re.subn(r"(?m)^  artwork: .*",value,text)
        assert n==1
        definition.write_text(text,encoding="utf-8")
        rows.append((card,guid,hashlib.sha256(raw.read_bytes()).hexdigest(),hashlib.sha256(png.read_bytes()).hexdigest(),im.getbbox(),len(im.getcolors(4096))-1))
    assert len(rows)==len(re.findall(r"fileID: 11400000, guid:",catalog))
    for frame in RUNTIME.glob("*.png"):
        sprite_meta(frame,template,17 if frame.stem=="Shell" else 0)
    with (HERE/"portraits.csv").open("w",newline="",encoding="utf-8") as f:
        writer=csv.writer(f)
        writer.writerow(["upgradeId","spriteGuid","rawSHA256","exportSHA256","occupiedBounds","opaqueColors"])
        writer.writerows(rows)

if __name__=="__main__":main()
