using System;
using System.Collections;
using System.Collections.Generic;
using Winfy.Pointer.Domain;

namespace Winfy.App.Application
{
    /// <summary>Lê os ponteiros desenhados pela página.</summary>
    static class CursorReader
    {
        public static List<CursorAsset> Read(IEnumerable raw)
        {
            var list = new List<CursorAsset>();
            foreach (Dictionary<string, object> c in raw)
            {
                var asset = new CursorAsset
                {
                    Role = (string)c["role"],
                    HotX = Convert.ToDouble(c["hotX"]),
                    HotY = Convert.ToDouble(c["hotY"]),
                    Jiffies = Convert.ToInt32(c["jiffies"]),
                };
                foreach (IEnumerable frame in (IEnumerable)c["frames"])
                {
                    var images = new List<CursorImage>();
                    foreach (Dictionary<string, object> i in frame)
                        images.Add(new CursorImage(Convert.ToInt32(i["size"]), Convert.FromBase64String((string)i["data"])));
                    asset.Frames.Add(images.ToArray());
                }
                list.Add(asset);
            }
            return list;
        }
    }
}
