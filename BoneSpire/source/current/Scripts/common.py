"""Read and write Bone Spire version 1 baked meshes."""
import argparse
from collections import defaultdict
import gzip
import math
from pathlib import Path
import struct
import numpy as np

def records(path):
    raw = gzip.decompress(path.read_bytes())
    assert raw[:5] == b'BSMD\x01'
    pos = 12
    for _ in range(struct.unpack_from('<I',raw,8)[0]):
        tier,material,kind,fill,count=struct.unpack_from('<BBBBI',raw,pos)
        start=pos+8;pos=start+count*24
        yield (tier,material,kind,fill),np.frombuffer(raw[start:pos],'<f4').reshape(-1,6)
    assert pos==len(raw)

def write(path, rows):
    stream=bytearray(b'BSMD\x01\0\0\0'+struct.pack('<I',len(rows)))
    for header,vertices in rows:
        stream.extend(struct.pack('<BBBBI',*header,len(vertices)))
        stream.extend(np.asarray(vertices,'<f4').tobytes())
    path.write_bytes(gzip.compress(bytes(stream),compresslevel=7,mtime=0))

