using UnityEngine;

public class ApeColor : MonoBehaviour
{
    public Renderer body;
    public Renderer[] parts;
    public int materialIndex;
    public Texture2D tintTexture;
    public Color furColor = Color.white; 

    
    private static Color32[] source;
    private static Texture2D sourceTex;

    private Texture2D tex;
    private Material mat;

    private void Start()
    {
        if (mat == null)
            SetColor(furColor);
    }

    private void MakeMaterial()
    {
       
        mat = body.materials[materialIndex];

        if (parts == null) return;
        foreach (Renderer r in parts)
        {
            if (r == null) continue;
            Material[] shared = r.sharedMaterials;
            if (materialIndex < shared.Length)
            {
                shared[materialIndex] = mat;
                r.sharedMaterials = shared;
            }
        }
    }

    // r, g, b each clamped to 0..9 and mapped to 0..1
    public void SetColorCode(int r, int g, int b)
    {
        SetColor(new Color(
            Mathf.Clamp(r, 0, 9) / 9f,
            Mathf.Clamp(g, 0, 9) / 9f,
            Mathf.Clamp(b, 0, 9) / 9f,
            1f));
    }

    public bool SetColorHex(string hex)
    {
        string text = hex.StartsWith("#") ? hex : "#" + hex;
        if (ColorUtility.TryParseHtmlString(text, out Color color))
        {
            SetColor(color);
            return true;
        }
        return false;
    }

    public void SetColor(Color c)
    {
        furColor = c;

        if (mat == null)
            MakeMaterial();

        // Cache source pixels (re-read if the tint texture changed)
        if (source == null || sourceTex != tintTexture)
        {
            source = tintTexture.GetPixels32();
            sourceTex = tintTexture;
        }

        if (tex == null)
        {
            tex = new Texture2D(tintTexture.width, tintTexture.height, TextureFormat.RGBA32, true, false);
            tex.name = "Gilla_Fur_" + name;
            tex.filterMode = tintTexture.filterMode;
            tex.wrapMode = tintTexture.wrapMode;
        }

        int r = Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255f);
        int g = Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255f);
        int b = Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255f);

        Color32[] result = new Color32[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            Color32 p = source[i];
            int a = p.a;
            result[i] = new Color32(
                (byte)((a * (r - 255) + 65025) * p.r / 65025),
                (byte)((a * (g - 255) + 65025) * p.g / 65025),
                (byte)((a * (b - 255) + 65025) * p.b / 65025),
                255);
        }

        tex.SetPixels32(result);
        tex.Apply(true);
        mat.mainTexture = tex;              
        if (mat.HasProperty("_BaseMap"))
            mat.SetTexture("_BaseMap", tex); 
    }

    private void OnDestroy()
    {
        if (tex != null) Destroy(tex);
        if (mat != null) Destroy(mat);
    }
}
