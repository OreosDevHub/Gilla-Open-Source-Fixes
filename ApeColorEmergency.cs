using System.Collections.Generic;
using UnityEngine;

public class ApeColorEmergency : MonoBehaviour
{
    public Renderer body;
    public Renderer[] parts;
    public int materialIndex;
    public Texture2D tintTexture;
    public Color furColor = Color.white;

    public Shader ApeFurShader;


    public float checkInterval = 0.5f;

    private const string ShaderName = "Gilla/ApeFur";

    private static Color32[] source;
    private static Texture2D sourceTex;

    private readonly List<Material> scratch = new List<Material>(8);
    private Texture2D tex;
    private Material mat;
    private float nextCheck;
    private bool gaveUp;


    private Color appliedColor;
    private Texture2D appliedTint;
    private bool hasApplied;

    private void Start()
    {
        SetColor(furColor);
    }

    private void Update()
    {
        if (gaveUp) return;

      
        if (!hasApplied || furColor != appliedColor || tintTexture != appliedTint)
        {
            SetColor(furColor);
            return;
        }

        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + checkInterval;

        if (MaterialMissing() || TextureStale())
        {
            Debug.LogWarning("Oh no because stripes project is ass the material broke, im fixing it now -> " + name + " is rebuilding", this);
            SetColor(furColor);
        }
    }

    private bool IsBad(Material m)
    {
        return m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader";
    }

    private bool RendererBroken(Renderer r)
    {
        if (r == null) return false;
        r.GetSharedMaterials(scratch);
        if (scratch.Count == 0) return true;
        if (materialIndex >= scratch.Count) return true;
        for (int i = 0; i < scratch.Count; i++)
            if (IsBad(scratch[i])) return true;
        return false;
    }

    private bool MaterialMissing()
    {
        if (mat == null) return true; 
        if (RendererBroken(body)) return true;
        if (parts != null)
            foreach (Renderer r in parts)
                if (RendererBroken(r)) return true;
        return false;
    }

    private bool TextureStale()
    {
        return mat != null && tex != null && mat.GetTexture("_BaseMap") != tex;
    }

    private Shader ResolveShader()
    {
        if (ApeFurShader == null) ApeFurShader = Shader.Find(ShaderName);
        return ApeFurShader;
    }

    private bool EnsureMaterial()
    {
        if (mat == null)
        {
            Shader sh = ResolveShader();
            if (sh == null)
            {
                Debug.LogError("Missing the Gilla/ApeFur shader you dumbass", this);
                gaveUp = true;
                return false;
            }
            mat = new Material(sh) { name = "Gilla_ApeFur_" + name };
            mat.SetColor("_BaseColor", Color.white);
        }

        Fix(body);
        if (parts != null)
            foreach (Renderer r in parts) Fix(r);
        return true;
    }

    private void Fix(Renderer r)
    {
        if (r == null) return;
        r.GetSharedMaterials(scratch);

        while (scratch.Count <= materialIndex) scratch.Add(null);

        bool changed = false;
        for (int i = 0; i < scratch.Count; i++)
        {
            if (i == materialIndex ? scratch[i] != mat : IsBad(scratch[i]))
            {
                scratch[i] = mat;
                changed = true;
            }
        }
        if (changed) r.SetSharedMaterials(scratch);
    }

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

        if (!EnsureMaterial()) return;


        appliedColor = c;
        appliedTint = tintTexture;
        hasApplied = true;

        if (tintTexture == null)
        {
            Debug.LogError("[ApeColorEmergency] tintTexture is not assigned.", this);
            return;
        }

        if (source == null || sourceTex != tintTexture)
        {
            source = tintTexture.GetPixels32();
            sourceTex = tintTexture;
        }

       
        if (tex != null && (tex.width != tintTexture.width || tex.height != tintTexture.height))
        {
            Destroy(tex);
            tex = null;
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

        mat.SetTexture("_BaseMap", tex);
        mat.SetTexture("_MainTex", tex); 
    }

    private void OnDestroy()
    {
        if (tex != null) Destroy(tex);
        if (mat != null) Destroy(mat);
    }
}
