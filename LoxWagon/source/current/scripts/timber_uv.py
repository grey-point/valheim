"""One continuous native plank sample per board, with stable board-to-board variation."""
import zlib
import numpy as np


def map_board(name, vertices, triangles, normals):
    seed = zlib.crc32(name.encode('utf-8'))
    lo = vertices.min(0)
    extent = np.maximum(vertices.max(0) - lo, .0001)
    grain_axis = int(np.argmax(extent))
    length = .76 + .18 * ((seed >> 3) & 255) / 255
    width = .60 + .32 * ((seed >> 11) & 255) / 255
    size = np.array([length, width])
    offset = .01 + (.98 - size) * np.array([(seed >> 17) & 127, (seed >> 24) & 127]) / 127
    uv = np.empty((len(triangles) * 3, 2))
    for i, face_axis in enumerate(np.argmax(np.abs(normals), axis=1)):
        if face_axis == grain_axis:
            axes = [axis for axis in range(3) if axis != face_axis]
        else:
            axes = [grain_axis, next(axis for axis in range(3) if axis not in (grain_axis, face_axis))]
        q = (vertices[triangles[i]][:, axes] - lo[axes]) / extent[axes]
        if seed & 1:
            q[:, 0] = 1 - q[:, 0]
        if seed & 2:
            q[:, 1] = 1 - q[:, 1]
        uv[i * 3:i * 3 + 3] = offset + q * size
    return 'floorWood' + str(seed % 6), uv
