using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Tools → UI → Vẽ khung thoại: tạo ảnh khung viền vàng (9-slice), bảng tên dạng tab, mũi tên ▼ và font Noto Serif cho TextMeshPro.
///   Assets/UI/KhungThoai.png, Assets/UI/BangTen.png, Assets/UI/MuiTen.png, Assets/Fonts/NotoSerif SDF.asset
/// </summary>
public static class LamUIThoai
{
    const string Folder = "Assets/Resources/UIThoai"; // Resources: InteractPrompt / ChoiceEvent tự dựng UI lúc chạy cần Resources.Load
    static readonly Color Vang = new Color(0.86f, 0.70f, 0.45f, 1f);
    static readonly Color Nen = new Color(0.085f, 0.07f, 0.06f, 0.9f);
    static readonly Color NenTen = new Color(0.17f, 0.125f, 0.095f, 0.97f);

    [MenuItem("Tools/UI/Vẽ khung thoại + font")]
    public static void Make()
    {
        Directory.CreateDirectory(Folder);
        Save(DrawFrame(128), Folder + "/KhungThoai.png", new Vector4(32, 32, 32, 32));
        Save(DrawTab(192, 64), Folder + "/BangTen.png", new Vector4(40, 0, 40, 0));
        Save(DrawChevron(64, 40), Folder + "/MuiTen.png", Vector4.zero);
        Save(DrawRound(64, 14f, new Color(0.125f, 0.145f, 0.185f, 0.94f)), Folder + "/NenGoiY.png", new Vector4(22, 22, 22, 22));
        Save(DrawRound(64, 12f, new Color(0.95f, 0.94f, 0.91f, 1f)), Folder + "/PhimE.png", new Vector4(18, 18, 18, 18));
        Save(DrawIcon(0), Folder + "/IconTroChuyen.png", Vector4.zero);
        Save(DrawIcon(1), Folder + "/IconNhat.png", Vector4.zero);
        Save(DrawIcon(2), Folder + "/IconCua.png", Vector4.zero);
        Save(DrawIcon(3), Folder + "/IconHang.png", Vector4.zero);
        Save(DrawIcon(4), Folder + "/IconXem.png", Vector4.zero);
        MakeFont();
        AssetDatabase.SaveAssets();
        Debug.Log("[UI] Đã tạo khung thoại, bảng tên, mũi tên và font Noto Serif SDF");
    }

    static void MakeFont()
    {
        const string fontPath = "Assets/Fonts/NotoSerif.ttf", outPath = "Assets/Fonts/NotoSerif SDF.asset";
        if (AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(outPath) != null) return;
        var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (font == null) { Debug.LogError("[UI] Thiếu " + fontPath); return; }
        // Dynamic: ký tự tiếng Việt nào dùng tới sẽ tự thêm vào atlas
        var fa = TMPro.TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, TMPro.AtlasPopulationMode.Dynamic, true);
        fa.name = "NotoSerif SDF";
        AssetDatabase.CreateAsset(fa, outPath);
        fa.atlasTexture.name = "NotoSerif Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
        fa.material.name = "NotoSerif Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        EditorUtility.SetDirty(fa);
    }

    // Khung: nền nâu sẫm bo nhẹ + đường viền vàng mảnh lùi vào trong + hạt kim cương ở 4 góc viền
    static Texture2D DrawFrame(int s)
    {
        var t = Blank(s, s);
        float inset = 10f, line = 1.6f, r = 6f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float dBox = RoundBox(p, new Vector2(s / 2f, s / 2f), new Vector2(s / 2f - 2f, s / 2f - 2f), r);
                Color c = Nen; c.a *= Mathf.Clamp01(0.5f - dBox);
                // viền vàng
                float dLine = Mathf.Abs(RoundBox(p, new Vector2(s / 2f, s / 2f), new Vector2(s / 2f - inset, s / 2f - inset), 2f));
                float aLine = Mathf.Clamp01(line - dLine + 0.5f) * 0.9f;
                // hạt kim cương ở 4 góc của đường viền
                float aDia = 0f;
                foreach (var cc in new[] { new Vector2(inset, inset), new Vector2(s - inset, inset), new Vector2(inset, s - inset), new Vector2(s - inset, s - inset) })
                    aDia = Mathf.Max(aDia, Mathf.Clamp01(4.5f - (Mathf.Abs(p.x - cc.x) + Mathf.Abs(p.y - cc.y)) + 0.5f));
                float a = Mathf.Max(aLine, aDia);
                t.SetPixel(x, y, Over(c, Vang, a));
            }
        t.Apply();
        return t;
    }

    // Bảng tên: tab 6 cạnh nhọn 2 đầu, nền nâu đỏ sẫm, viền vàng ngoài + viền vàng mờ trong
    static Texture2D DrawTab(int w, int h)
    {
        var t = Blank(w, h);
        Vector2[] poly = { new Vector2(3, h / 2f), new Vector2(26, h - 3), new Vector2(w - 26, h - 3), new Vector2(w - 3, h / 2f), new Vector2(w - 26, 3), new Vector2(26, 3) };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = PolyDist(p, poly);
                Color c = NenTen; c.a *= Mathf.Clamp01(0.5f - d);
                float aOut = Mathf.Clamp01(1.8f - Mathf.Abs(d + 1f) + 0.5f);
                float aIn = Mathf.Clamp01(0.9f - Mathf.Abs(d + 6f) + 0.5f) * 0.45f;
                t.SetPixel(x, y, Over(c, Vang, Mathf.Max(aOut, aIn)));
            }
        t.Apply();
        return t;
    }

    // Mũi tên ▼ vàng
    static Texture2D DrawChevron(int w, int h)
    {
        var t = Blank(w, h);
        Vector2 a = new Vector2(10, h - 10), b = new Vector2(w / 2f, 10), c2 = new Vector2(w - 10, h - 10);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(SegDist(p, a, b), SegDist(p, b, c2));
                float al = Mathf.Clamp01(4.5f - d + 0.5f);
                Color col = Vang; col.a = al;
                t.SetPixel(x, y, col);
            }
        t.Apply();
        return t;
    }

    static Texture2D DrawRound(int s, float r, Color col)
    {
        var t = Blank(s, s);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = RoundBox(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s / 2f, s / 2f), new Vector2(s / 2f - 1f, s / 2f - 1f), r);
                Color c = col; c.a *= Mathf.Clamp01(0.5f - d);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    static float Cap(Vector2 p, Vector2 a, Vector2 b, float r) => SegDist(p, a, b) - r;

    // icon nét vàng 64x64: 0 trò chuyện, 1 bàn tay (nhặt), 2 cửa, 3 thùng hàng, 4 kính lúp (xem)
    static Texture2D DrawIcon(int kind)
    {
        int s = 64; var t = Blank(s, s); float w = 1.9f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d; // khoảng cách tới nét vẽ
                switch (kind)
                {
                    case 0: // bong bóng chat
                        d = Mathf.Abs(RoundBox(p, new Vector2(33, 36), new Vector2(21, 15), 11f));
                        d = Mathf.Min(d, Mathf.Min(SegDist(p, new Vector2(18, 24), new Vector2(13, 11)), SegDist(p, new Vector2(13, 11), new Vector2(27, 21))));
                        break;
                    case 1: // bàn tay: lòng bàn tay + 4 ngón + ngón cái (viền của khối hợp)
                        float u = RoundBox(p, new Vector2(33, 22), new Vector2(13, 12), 6f);
                        u = Mathf.Min(u, Cap(p, new Vector2(23, 30), new Vector2(23, 47), 3.6f));
                        u = Mathf.Min(u, Cap(p, new Vector2(30, 32), new Vector2(30, 53), 3.6f));
                        u = Mathf.Min(u, Cap(p, new Vector2(37, 32), new Vector2(37, 52), 3.6f));
                        u = Mathf.Min(u, Cap(p, new Vector2(44, 30), new Vector2(44, 45), 3.6f));
                        u = Mathf.Min(u, Cap(p, new Vector2(21, 18), new Vector2(11, 30), 3.6f));
                        d = Mathf.Abs(u);
                        break;
                    case 2: // cửa + tay nắm
                        d = Mathf.Abs(RoundBox(p, new Vector2(32, 32), new Vector2(13, 23), 1.5f));
                        d = Mathf.Min(d, (p - new Vector2(39, 32)).magnitude - 1.2f);
                        d = Mathf.Min(d, SegDist(p, new Vector2(10, 9), new Vector2(54, 9)));
                        break;
                    case 3: // thùng hàng (khối hộp)
                        Vector2[] h = { new Vector2(32, 56), new Vector2(52, 46), new Vector2(52, 21), new Vector2(32, 10), new Vector2(12, 21), new Vector2(12, 46) };
                        d = 1e9f;
                        for (int i = 0; i < 6; i++) d = Mathf.Min(d, SegDist(p, h[i], h[(i + 1) % 6]));
                        d = Mathf.Min(d, Mathf.Min(SegDist(p, new Vector2(12, 46), new Vector2(32, 35)), SegDist(p, new Vector2(32, 35), new Vector2(52, 46))));
                        d = Mathf.Min(d, SegDist(p, new Vector2(32, 35), new Vector2(32, 10)));
                        break;
                    default: // kính lúp
                        d = Mathf.Abs((p - new Vector2(28, 36)).magnitude - 15f);
                        d = Mathf.Min(d, SegDist(p, new Vector2(39, 25), new Vector2(52, 12)) - 1.2f);
                        break;
                }
                Color c = Vang; c.a = Mathf.Clamp01(w - d + 0.5f);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    static float RoundBox(Vector2 p, Vector2 c, Vector2 half, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(r, r);
        return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
    }

    // khoảng cách có dấu tới đa giác lồi (âm = bên trong), xấp xỉ bằng cạnh xa nhất
    static float PolyDist(Vector2 p, Vector2[] poly)
    {
        float d = -1e9f;
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
            Vector2 e = (b - a).normalized;
            Vector2 n = new Vector2(-e.y, e.x); // đỉnh xếp theo chiều kim đồng hồ (trục y hướng lên) → pháp tuyến này hướng ra ngoài
            d = Mathf.Max(d, Vector2.Dot(p - a, n));
        }
        return d;
    }

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * k)).magnitude;
    }

    static Color Over(Color under, Color over, float a)
    {
        float outA = a + under.a * (1 - a);
        if (outA < 1e-4f) return new Color(0, 0, 0, 0);
        Color c = (over * a + under * under.a * (1 - a)) / outA; c.a = outA;
        return c;
    }

    static Texture2D Blank(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        t.SetPixels(px);
        return t;
    }

    static void Save(Texture2D t, string path, Vector4 border)
    {
        File.WriteAllBytes(path, t.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.spriteBorder = border;
        imp.SaveAndReimport();
    }
}
