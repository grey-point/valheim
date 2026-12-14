using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace GreyPoint.BoneSpire;

internal static class SpireThumbnail
{
    private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();
    internal static void Apply(GameObject prefab, string name)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        if (!Icons.TryGetValue(name, out var sprite))
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                string file = Path.Combine(BoneSpirePlugin.AssetDirectory, name + "-icon.png");
                if (!texture.LoadImage(File.ReadAllBytes(file), true)) throw new InvalidDataException(file);
                sprite = Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f));
                Icons.Add(name,sprite);
            }
            catch { Object.Destroy(texture); throw; }
        }
        prefab.GetComponent<Piece>().m_icon = sprite;
    }
    internal static void Dispose()
    {
        foreach (var icon in Icons.Values) { Object.Destroy(icon.texture); Object.Destroy(icon); }
        Icons.Clear();
    }
}
