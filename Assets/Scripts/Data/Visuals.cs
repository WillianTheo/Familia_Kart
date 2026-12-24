using System.Collections.Generic;
using UnityEngine;

namespace KartFamilia
{
    /// <summary>
    /// Materiais coloridos em cache e primitivas montadas por codigo.
    /// Direcao de arte: diorama de brinquedo estilo Link's Awakening (remake) —
    /// cores pastel saturadas, superficies macias com brilho de plastico,
    /// formas arredondadas e fofas.
    /// </summary>
    public static class Visuals
    {
        static readonly Dictionary<Color, Material> Cache = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> GlossyCache = new Dictionary<Color, Material>();
        static readonly Dictionary<string, Material> EmissiveCache = new Dictionary<string, Material>();
        static readonly Dictionary<Color, Material> TransparentCache = new Dictionary<Color, Material>();
        static readonly Dictionary<string, Mesh> ConeCache = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> TexturedCache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<Color, Material> ChromeCache = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> RubberCache = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> TranslucentCache = new Dictionary<Color, Material>();
        static readonly Dictionary<string, Mesh> RoundedBoxCache = new Dictionary<string, Mesh>();
        static Mesh _sphereMesh;
        static Shader _shader;
        static Material _fontDepthTested; // clone cacheado p/ baloes de fala

        /// <summary>
        /// Shader base de todos os materiais. CUIDADO (bug da tela preta no
        /// Android, build #2): sem nenhum material asset no projeto, o Unity
        /// REMOVE o shader Standard do build (shader stripping) e
        /// Shader.Find("Standard") volta null; new Material(null) lanca
        /// excecao e derrubava o Awake antes da camera existir.
        /// Defesas, nesta ordem:
        /// 1) Assets/Resources/StandardKeepAlive.mat referencia o Standard,
        ///    forcando a inclusao dele no build (Resources sempre entra);
        /// 2) se mesmo assim vier null, usa o shader desse material;
        /// 3) ultimo recurso: Sprites/Default (sempre incluido), sem luz
        ///    mas com cor — feio, porem nunca tela preta.
        /// </summary>
        public static Shader StdShader
        {
            get
            {
                if (_shader != null) return _shader;
                _shader = Shader.Find("Standard");
                if (_shader == null)
                {
                    var keepAlive = Resources.Load<Material>("StandardKeepAlive");
                    if (keepAlive != null) _shader = keepAlive.shader;
                }
                if (_shader == null) _shader = Shader.Find("Sprites/Default");
                if (_shader == null) _shader = Shader.Find("Hidden/Internal-Colored");
                // Piso absoluto: o shader de erro interno sempre existe no
                // player. new Material(null) lanca excecao; material rosa
                // feio e melhor que boot quebrado.
                if (_shader == null) _shader = Shader.Find("Hidden/InternalErrorShader");
                return _shader;
            }
        }

        static Shader Std { get { return StdShader; } }

        /// <summary>
        /// TextMesh criado por script pode nascer sem fonte/material
        /// validos no aparelho: sem a fonte embutida atribuida, os
        /// glifos saem empilhados uns sobre os outros (foi o que
        /// aconteceu com o "KART DA FAMILIA" da faixa de largada na
        /// build #3). Atribui a fonte embutida do Unity e o material
        /// dela (o atlas dos glifos mora no material).
        /// "LegacyRuntime.ttf" e o nome no Unity 6; "Arial.ttf" era o
        /// nome antigo, tentado so se o novo nao vier.
        /// </summary>
        public static void ApplyBuiltinFont(TextMesh tm)
        {
            if (tm == null) return;
            var builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (builtinFont == null) return;
            tm.font = builtinFont;
            var renderer = tm.GetComponent<MeshRenderer>();
            if (builtinFont.material != null && renderer != null)
                renderer.sharedMaterial = builtinFont.material;
        }

        /// <summary>
        /// Igual ao ApplyBuiltinFont, mas com teste de profundidade
        /// (ZTest LEqual) num clone cacheado do material da fonte. O
        /// material original usa ZTest Always (texto "x-ray": aparece
        /// atraves de parede/kart); para o balao de fala isso vazava a
        /// frase por tras do cenario. O clone e um so para todos os
        /// baloes (sem vazar material por kart) e a textura do atlas e
        /// refrescada a cada chamada, pois a fonte dinamica pode
        /// recriar o atlas quando entram glifos novos.
        /// </summary>
        public static void ApplyBuiltinFontDepthTested(TextMesh tm)
        {
            if (tm == null) return;
            var builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (builtinFont == null || builtinFont.material == null)
            {
                ApplyBuiltinFont(tm);
                return;
            }
            tm.font = builtinFont;
            if (_fontDepthTested == null)
            {
                _fontDepthTested = new Material(builtinFont.material);
                _fontDepthTested.name = "FonteBalaoDepthTest";
                // GUI/Text Shader le o ZTest de unity_GUIZTestMode; outros
                // shaders de texto expoem _ZTest. Setar os dois e inofensivo
                // onde a propriedade nao existe.
                _fontDepthTested.SetInt("unity_GUIZTestMode",
                    (int)UnityEngine.Rendering.CompareFunction.LessEqual);
                _fontDepthTested.SetInt("_ZTest",
                    (int)UnityEngine.Rendering.CompareFunction.LessEqual);
            }
            _fontDepthTested.mainTexture = builtinFont.material.mainTexture;
            var renderer = tm.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = _fontDepthTested;
        }

        /// <summary>Material padrao do diorama: fosco macio, leve brilho de vinil.</summary>
        public static Material Mat(Color color)
        {
            Material m;
            // m == null tambem pega fake-null (material destruido): recria.
            if (Cache.TryGetValue(color, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            m.SetFloat("_Metallic", 0f);
            // Brilho contido: pastel saturado sem veu especular do sol.
            // 0.24 le como vinil fosco de brinquedo; acima disso o sol
            // quente lava a cor das copas/paredes viradas para ele.
            m.SetFloat("_Glossiness", 0.24f);
            // Rugosidade variada por ruido: o reflexo do sol quebra em
            // manchas macias em vez de veu plastico uniforme (truque
            // anti-plastico do reel, sem mudar a cor pastel).
            ApplySurfaceMaps(m, null, 0f, 0f, 0.24f, 0.55f, "MatBase");
            m.enableInstancing = true;
            Cache[color] = m;
            return m;
        }

        /// <summary>Pintura de brinquedo envernizada (carroceria do kart, telhados).</summary>
        public static Material Glossy(Color color)
        {
            Material m;
            // m == null tambem pega fake-null (material destruido): recria.
            if (GlossyCache.TryGetValue(color, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            // Verniz sobre plastico pintado nao e metal: metallic > 0
            // escurece o difuso e tinge o reflexo, sujando o pastel.
            // O brilho vem so do glossiness (0.78: reflexo do sol
            // definido, mas sem virar espelho no celular).
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", 0.78f);
            ApplySurfaceMaps(m, null, 0f, 0f, 0.78f, 0.22f, "Verniz");
            m.enableInstancing = true;
            GlossyCache[color] = m;
            return m;
        }

        /// <summary>Material emissivo em cache (janelas, farois, lampadas).</summary>
        public static Material Emissive(Color color, float intensity)
        {
            string key = color.r + "|" + color.g + "|" + color.b + "|" + intensity;
            Material m;
            // m == null tambem pega fake-null (material destruido): recria.
            if (EmissiveCache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", 0.35f);
            m.enableInstancing = true;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            EmissiveCache[key] = m;
            return m;
        }

        /// <summary>
        /// Emissivo SEM cache, para material animado por codigo (luzinhas
        /// do portal, janelas, globos): pulsar o material em cache
        /// pulsaria junto qualquer outro objeto com a mesma cor (kart,
        /// item), entao quem anima ganha material proprio e registra o
        /// pulso no MaterialAnimator. Um por sistema, nao por objeto.
        /// </summary>
        public static Material UniqueEmissive(Color color, float intensity)
        {
            var m = new Material(Std);
            m.color = color;
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", 0.35f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            return m;
        }

        /// <summary>
        /// Material transparente padrao (sombra bolha do kart). A cor carrega
        /// o alfa. Receita conservadora do shader Standard embutido.
        /// </summary>
        public static Material Transparent(Color color)
        {
            Material m;
            // m == null tambem pega fake-null (material destruido): recria.
            if (TransparentCache.TryGetValue(color, out m) && m != null) return m;
            m = MakeTransparent(color);
            TransparentCache[color] = m;
            return m;
        }

        /// <summary>Transparente sem cache, para alfa animado por objeto (fumaca).</summary>
        public static Material UniqueTransparent(Color color)
        {
            return MakeTransparent(color);
        }

        static Material MakeTransparent(Color color)
        {
            var m = new Material(Std);
            m.color = color;
            m.SetFloat("_Mode", 3f); // Transparent
            m.SetFloat("_Metallic", 0f);
            // Leve sheen: ondinhas/brilhos do lago pegam um fio de sol
            m.SetFloat("_Glossiness", 0.15f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            return m;
        }

        /// <summary>
        /// Material com textura procedural quase-branca (a cor vem do
        /// material): telha, madeira, pedra, reboco e folha ganham
        /// relevo de maquete sem nenhum asset novo. Cacheado por
        /// textura+cor+escala+brilho; texturas tem no maximo 128px.
        /// </summary>
        public static Material Textured(Color color, Texture2D tex,
            float glossiness, float scaleX = 1f, float scaleY = 1f,
            Texture2D bump = null, float bumpScale = 0f,
            float glossVariation = 0f, float emissive = 0f)
        {
            if (tex == null) return Mat(color);
            string key = tex.name + "|" + color.r + "|" + color.g + "|" + color.b
                + "|" + glossiness + "|" + scaleX + "|" + scaleY
                + "|" + (bump != null ? bump.name : "-") + "|" + bumpScale
                + "|" + glossVariation + "|" + emissive;
            Material m;
            if (TexturedCache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(scaleX, scaleY);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", glossiness);
            if (bump != null || glossVariation > 0f)
                ApplySurfaceMaps(m, bump, bumpScale, 0f, glossiness,
                    glossVariation, tex.name);
            if (bump != null)
                m.SetTextureScale("_BumpMap", new Vector2(scaleX, scaleY));
            if (emissive > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * emissive);
            }
            m.enableInstancing = true;
            TexturedCache[key] = m;
            return m;
        }

        /// <summary>Telhado envernizado com fileiras de telhas.</summary>
        public static Material RoofMat(Color color)
        {
            // UV do cone da a volta inteira (u 0..1): 8 repeticoes =
            // telhas legiveis sem virar ruido de longe.
            return Textured(color, RoofTexture(), 0.72f, 8f, 3f, RoofNormal(), 0.55f, 0.30f);
        }

        /// <summary>Madeira pintada com tabuas e veio sutil.</summary>
        public static Material WoodMat(Color color, float repeatX = 1f)
        {
            return Textured(color, WoodTexture(), 0.30f, repeatX, 1f, WoodNormal(), 0.45f, 0.45f);
        }

        /// <summary>Pedra de maquete: blocos arredondados com junta.</summary>
        public static Material StoneMat(Color color, float repeatX = 2f)
        {
            return Textured(color, StoneTexture(), 0.18f, repeatX, 1f, StoneNormal(), 0.80f, 0.50f);
        }

        /// <summary>Parede rebocada pastel, so um grao de tinta.</summary>
        public static Material StuccoMat(Color color, float repeatX = 3f)
        {
            return Textured(color, StuccoTexture(), 0.22f, repeatX, 1.5f, StuccoNormal(), 0.30f, 0.50f);
        }

        /// <summary>Copa de arvore/arbusto com pontinhos de folha.</summary>
        public static Material CanopyMat(Color color)
        {
            var m = Textured(color, LeafTexture(), 0.20f, 2f, 2f, LeafNormal(), 0.50f, 0.55f, 0.10f);
            // Balanco de folhagem sem vertice nem renderer novo: o UV da
            // textura de folhinhas oscila um fio (amplitude 0.006, periodo
            // ~11s) em TODAS as copas/cercas vivas daquele verde de uma
            // vez. Fase derivada da cor: verdes vizinhos nao balancam em
            // unissono. Registro idempotente (cache devolve o mesmo
            // material; o animador ignora duplicado).
            float phase = (color.r * 7.3f + color.g * 13.1f + color.b * 3.7f) % 6.283f;
            MaterialAnimator.RegisterUvSway(m, 0.006f, 0.55f, phase);
            return m;
        }


        // ---- Passada 5: tecnicas do reel, versao diorama ----
        // Ruido procedural multi-oitava (value noise periodico, sem
        // costura), normal maps gerados de altura em codigo e mapa de
        // rugosidade (metallic/smoothness) variado por ruido. Tudo
        // textura pequena gerada na hora, zero asset, zero shader novo:
        // so variantes do Standard (_NORMALMAP/_METALLICGLOSSMAP), com
        // keep-alives em Resources para nenhuma variante ser removida
        // do build (licao da tela preta).

        /// <summary>Value noise periodico 0..1: costura invisivel ao repetir.</summary>
        static float ValueNoise(float x, float y, int period, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);
            int x0 = ((ix % period) + period) % period;
            int y0 = ((iy % period) + period) % period;
            int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
            float a = CellHash(x0, y0, seed), b = CellHash(x1, y0, seed);
            float c = CellHash(x0, y1, seed), d = CellHash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        /// <summary>Ruido fractal: oitavas dobrando frequencia, metade da amplitude.</summary>
        public static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int period = basePeriod;
            for (int o = 0; o < octaves; o++)
            {
                sum += ValueNoise(u * period, v * period, period, seed + o * 101) * amp;
                norm += amp;
                amp *= 0.5f;
                period *= 2;
            }
            return sum / norm;
        }

        /// <summary>Textura de ruido quase-branca entre low e high (multiplicador).</summary>
        public static Texture2D NoiseTexture(string name, int size, int seed,
            int basePeriod, int octaves, float low, float high)
        {
            Texture2D tex;
            if (TextureCache.TryGetValue(name, out tex) && tex != null) return tex;
            tex = new Texture2D(size, size);
            tex.name = name;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n = Fbm(x / (float)size, y / (float)size,
                        basePeriod, octaves, seed);
                    float v = Mathf.Lerp(low, high, n);
                    tex.SetPixel(x, y, new Color(v, v, v));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 8;
            TextureCache[name] = tex;
            return tex;
        }

        /// <summary>
        /// Normal map gerado de uma funcao de altura (gradiente com
        /// wrap, entao repete sem costura). Espaco tangente padrao do
        /// Unity (verde para cima). strength controla o relevo.
        /// </summary>
        public static Texture2D NormalTexture(string name, int size,
            System.Func<int, int, float> height, float strength)
        {
            Texture2D tex;
            if (TextureCache.TryGetValue(name, out tex) && tex != null) return tex;
            tex = new Texture2D(size, size);
            tex.name = name;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (height((x + 1) % size, y)
                        - height((x + size - 1) % size, y)) * strength;
                    float dy = (height(x, (y + 1) % size)
                        - height(x, (y + size - 1) % size)) * strength;
                    var n = new Vector3(-dx, -dy, 1f).normalized;
                    tex.SetPixel(x, y, new Color(
                        n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            TextureCache[name] = tex;
            return tex;
        }

        /// <summary>Normal de ruido fractal (asfalto, terra, grama, agua).</summary>
        public static Texture2D NoiseNormalTexture(string name, int size,
            int seed, int basePeriod, int octaves, float strength)
        {
            return NormalTexture(name, size,
                (x, y) => Fbm(x / (float)size, y / (float)size,
                    basePeriod, octaves, seed), strength);
        }

        // Mapa metallic/smoothness do Standard: R = metallic,
        // A = smoothness. A rugosidade varia com ruido fractal em
        // volta do valor base: e o que mata o "plastico uniforme".
        static Texture2D MetallicGlossTexture(string key, float metallic,
            float gloss, float variation)
        {
            string name = "Rugosidade|" + key + "|" + metallic + "|" + gloss
                + "|" + variation;
            Texture2D tex;
            if (TextureCache.TryGetValue(name, out tex) && tex != null) return tex;
            const int size = 128;
            int seed = 17;
            foreach (char ch in key) seed = seed * 31 + ch;
            tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            tex.name = name;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float n = Fbm(x / (float)size, y / (float)size, 4, 4, seed);
                    float smooth = Mathf.Clamp01(gloss
                        * (1f - variation * 0.5f + variation * n));
                    tex.SetPixel(x, y, new Color(metallic, 0f, 0f, smooth));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            TextureCache[name] = tex;
            return tex;
        }

        /// <summary>
        /// Aplica normal map e/ou rugosidade variada a um material
        /// Standard qualquer (tambem os montados a mao na pista/agua).
        /// Com mapa de rugosidade, _Glossiness vira multiplicador 1 e
        /// o valor absoluto mora no alfa do mapa.
        /// </summary>
        public static void ApplySurfaceMaps(Material m, Texture2D bump,
            float bumpScale, float metallic, float gloss,
            float glossVariation, string key)
        {
            if (m == null) return;
            if (bump != null)
            {
                m.SetTexture("_BumpMap", bump);
                m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (glossVariation > 0f)
            {
                m.SetTexture("_MetallicGlossMap",
                    MetallicGlossTexture(key, metallic, gloss, glossVariation));
                m.EnableKeyword("_METALLICGLOSSMAP");
                m.SetFloat("_Metallic", 1f); // multiplicador do mapa
                m.SetFloat("_Glossiness", 1f);
            }
            else
            {
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Glossiness", gloss);
            }
        }

        /// <summary>Cromo/metal polido de brinquedo (aro, escapamento, sininho).</summary>
        public static Material Chrome(Color color)
        {
            Material m;
            if (ChromeCache.TryGetValue(color, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            ApplySurfaceMaps(m, null, 0f, 0.85f, 0.92f, 0.15f, "Cromo");
            m.enableInstancing = true;
            ChromeCache[color] = m;
            return m;
        }

        /// <summary>Borracha de pneu: fosca de verdade, sulco em normal map.</summary>
        public static Material Rubber(Color color)
        {
            Material m;
            if (RubberCache.TryGetValue(color, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            // Sulcos diagonais ao redor da banda (UV do cilindro da a
            // volta no U): altura em dente de serra desencontrado.
            var tread = NormalTexture("SulcoPneuNormal", 128, (x, y) =>
            {
                int band = ((x + (y / 32) * 8) % 32);
                float h = band < 16 ? band / 16f : 1f - (band - 16) / 16f;
                return h * 0.7f + Fbm(x / 128f, y / 128f, 8, 3, 91) * 0.3f;
            }, 1.6f);
            ApplySurfaceMaps(m, tread, 0.7f, 0f, 0.07f, 0.60f, "Borracha");
            m.mainTextureScale = new Vector2(6f, 1f);
            m.SetTextureScale("_BumpMap", new Vector2(6f, 1f));
            m.enableInstancing = true;
            RubberCache[color] = m;
            return m;
        }

        /// <summary>
        /// Transluzido barato (bandeirola, bandeira): emissivo leve na
        /// propria cor + dois lados desenhados imitam a luz atravessando
        /// o tecido contra o sol, sem shader de SSS. O emissivo e
        /// contido para nao virar neon no diorama pastel.
        /// </summary>
        public static Material Translucent(Color color)
        {
            Material m;
            if (TranslucentCache.TryGetValue(color, out m) && m != null) return m;
            m = new Material(Std);
            m.color = color;
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", 0.30f);
            m.SetInt("_Cull", 0); // desenha os dois lados do tecido
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 0.22f);
            m.enableInstancing = true;
            TranslucentCache[color] = m;
            return m;
        }

        // Hash deterministico 0..1 por celula: variacao estavel entre
        // builds (nada de Random sem semente mudando o cenario).
        static float CellHash(int x, int y, int seed)
        {
            int h = x * 374761393 + y * 668265263 + seed * 974634211;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 1023) / 1023f;
        }

        static Texture2D MakeTexture(string name, int size,
            System.Func<int, int, float> shade)
        {
            Texture2D tex;
            if (TextureCache.TryGetValue(name, out tex) && tex != null) return tex;
            tex = new Texture2D(size, size);
            tex.name = name;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float v = Mathf.Clamp(shade(x, y), 0.55f, 1.12f);
                    tex.SetPixel(x, y, new Color(v, v, v));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            TextureCache[name] = tex;
            return tex;
        }

        static Texture2D RoofTexture()
        {
            // Fileiras de telha: sombra na borda inferior de cada
            // fileira, junta vertical desencontrada e leve variacao
            // por telha. Contraste contido para nao brigar com o sol.
            return MakeTexture("Telhas", 128, (x, y) =>
            {
                int row = y / 16;
                int inRow = y % 16;
                int col = (x + (row % 2) * 8) / 16;
                float v = 0.94f + CellHash(col, row, 11) * 0.10f;
                if (inRow < 2) v *= 0.78f;            // sombra da fileira
                else if (inRow < 4) v *= 1.05f;       // brilho do beiral
                if ((x + (row % 2) * 8) % 16 == 0) v *= 0.86f; // junta
                return v;
            });
        }

        static Texture2D RoofNormal()
        {
            return NormalTexture("TelhasNormal", 128, (x, y) =>
            {
                int row = y / 16;
                int inRow = y % 16;
                float h = inRow / 16f; // sobe ate a fileira seguinte
                if ((x + (row % 2) * 8) % 16 == 0) h -= 0.35f;
                return h + CellHash((x + (row % 2) * 8) / 16, row, 11) * 0.12f;
            }, 2.2f);
        }

        static Texture2D WoodTexture()
        {
            // Tabuas horizontais com veio senoidal e um nozinho raro.
            return MakeTexture("Madeira", 128, (x, y) =>
            {
                int plank = y / 32;
                float v = 0.95f + CellHash(plank, 3, 23) * 0.07f;
                float grain = Mathf.Sin((y + Mathf.Sin(x * 0.11f) * 2.2f) * 1.35f);
                v *= 0.985f + grain * 0.025f;
                if (y % 32 < 2) v *= 0.80f;           // junta da tabua
                if (CellHash(x / 16, y / 16, 37) > 0.965f
                    && (x % 16) > 5 && (x % 16) < 11
                    && (y % 16) > 5 && (y % 16) < 11) v *= 0.88f; // no
                return v;
            });
        }

        static Texture2D WoodNormal()
        {
            return NormalTexture("MadeiraNormal", 128, (x, y) =>
            {
                float grain = Mathf.Sin((y + Mathf.Sin(x * 0.11f) * 2.2f) * 1.35f);
                float h = 0.5f + grain * 0.18f;
                if (y % 32 < 2) h -= 0.45f;
                return h;
            }, 1.8f);
        }

        static Texture2D StoneTexture()
        {
            // Blocos desencontrados com junta escura e topo claro:
            // le como pedra empilhada de maquete mesmo de longe.
            return MakeTexture("Pedra", 128, (x, y) =>
            {
                int row = y / 32;
                int col = (x + (row % 2) * 32) / 64;
                float v = 0.93f + CellHash(col, row, 41) * 0.11f;
                int lx = (x + (row % 2) * 32) % 64;
                int ly = y % 32;
                if (lx < 3 || ly < 3) v *= 0.76f;     // junta
                else if (ly > 27) v *= 1.05f;         // luz no topo
                v *= 0.99f + CellHash(x, y, 43) * 0.03f;
                return v;
            });
        }

        static Texture2D StoneNormal()
        {
            return NormalTexture("PedraNormal", 128, (x, y) =>
            {
                int row = y / 32;
                int lx = (x + (row % 2) * 32) % 64;
                int ly = y % 32;
                float edge = Mathf.Min(Mathf.Min(lx, 63 - lx),
                    Mathf.Min(ly, 31 - ly));
                float h = Mathf.Clamp01(edge / 7f); // bloco abaulado
                return h * 0.85f + Fbm(x / 128f, y / 128f, 8, 3, 43) * 0.15f;
            }, 2.6f);
        }

        static Texture2D StuccoTexture()
        {
            // Grao finissimo de tinta/reboco: quebra o plastico
            // chapado da parede sem sujar o pastel.
            return MakeTexture("Reboco", 128, (x, y) =>
            {
                float blotch = CellHash(x / 24, y / 24, 53);
                float grain = CellHash(x, y, 59);
                return 0.965f + blotch * 0.045f + grain * 0.025f;
            });
        }

        static Texture2D StuccoNormal()
        {
            return NoiseNormalTexture("RebocoNormal", 128, 53, 6, 4, 4f);
        }

        static Texture2D LeafTexture()
        {
            // Cachinhos de folha: celulas de 8px com tom proprio e
            // pontinho claro de sol em algumas. Na esfera da copa
            // vira textura de folhagem de brinquedo, nao ruido.
            return MakeTexture("Folhas", 128, (x, y) =>
            {
                float cell = CellHash(x / 8, y / 8, 67);
                float v = 0.88f + cell * 0.20f;
                if (CellHash(x / 4, y / 4, 71) > 0.90f) v *= 1.07f;
                if (CellHash(x, y, 73) > 0.985f) v *= 0.82f;
                return v;
            });
        }

        static Texture2D LeafNormal()
        {
            // Cachinhos abaulados: cada celula de folha vira uma
            // bolhazinha de relevo, como copa de maquete esculpida.
            return NormalTexture("FolhasNormal", 128, (x, y) =>
            {
                float cell = CellHash(x / 8, y / 8, 67);
                float lx = (x % 8) / 8f - 0.5f, ly = (y % 8) / 8f - 0.5f;
                float dome = Mathf.Clamp01(1f - (lx * lx + ly * ly) * 3.2f);
                return cell * 0.45f + dome * 0.55f;
            }, 2.0f);
        }

        /// <summary>
        /// Toalha xadrez de piquenique (vermelho/branco de verdade,
        /// nao multiplicador): 64px, repetida pela escala do material.
        /// </summary>
        public static Texture2D GinghamTexture()
        {
            Texture2D tex;
            if (TextureCache.TryGetValue("ToalhaXadrez", out tex) && tex != null)
                return tex;
            tex = new Texture2D(64, 64);
            tex.name = "ToalhaXadrez";
            var red = new Color(0.92f, 0.32f, 0.30f);
            var cream = new Color(0.99f, 0.96f, 0.90f);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    bool vx = (x / 16) % 2 == 0;
                    bool hy = (y / 16) % 2 == 0;
                    Color c = vx && hy ? red
                        : vx || hy ? Color.Lerp(red, cream, 0.55f) : cream;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            TextureCache["ToalhaXadrez"] = tex;
            return tex;
        }

        /// <summary>
        /// Disco macio com alfa radial (centro cheio, borda zero): aplicado
        /// num material transparente sobre a tampa de um cilindro achatado,
        /// vira sombra de nuvem/reflexo sem borda dura de adesivo. Branco:
        /// a cor e o alfa final vem do material.
        /// </summary>
        public static Texture2D SoftDiscTexture()
        {
            Texture2D tex;
            if (TextureCache.TryGetValue("DiscoMacio", out tex) && tex != null)
                return tex;
            const int size = 64;
            tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            tex.name = "DiscoMacio";
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x / (float)(size - 1) * 2f - 1f;
                    float dy = y / (float)(size - 1) * 2f - 1f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - dist) / 0.55f);
                    a = a * a * (3f - 2f * a); // smoothstep manual
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            TextureCache["DiscoMacio"] = tex;
            return tex;
        }

        /// <summary>
        /// Desliga a projecao de sombra (e opcionalmente o recebimento) de
        /// pecinhas/fundo: grande economia no passe de sombras do Android
        /// sem perda visivel da camera de perseguicao.
        /// </summary>
        public static GameObject NoShadow(GameObject go, bool alsoReceive = false)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (alsoReceive) renderer.receiveShadows = false;
            }
            return go;
        }

        class CombineGroup
        {
            public Material Material;
            public int Layout;
            public int VertexCount;
            public readonly List<CombineInstance> Instances =
                new List<CombineInstance>();
            public readonly List<GameObject> Items = new List<GameObject>();
        }

        // Canais de vertice presentes (UV/normais/cores). CombineMeshes
        // exige o mesmo layout em todas as instancias do grupo; cone sem
        // UV misturado com esfera/caixa no mesmo material nao funde.
        static int LayoutOf(Mesh mesh, Dictionary<Mesh, int> cache)
        {
            int layout;
            if (cache.TryGetValue(mesh, out layout)) return layout;
            layout = 0;
            if (mesh.uv != null && mesh.uv.Length > 0) layout |= 1;
            if (mesh.normals != null && mesh.normals.Length > 0) layout |= 2;
            if (mesh.colors != null && mesh.colors.Length > 0) layout |= 4;
            if (mesh.tangents != null && mesh.tangents.Length > 0) layout |= 8;
            cache[mesh] = layout;
            return layout;
        }

        /// <summary>
        /// Funde pecinhas estaticas numa malha so por material (arvores,
        /// flores, cones, torcida...): centenas de renderizadores viram
        /// um punhado, sem mudar um pixel do cenario. So para objetos que
        /// nunca se mexem em relacao a root (se root se move, como as pas
        /// do moinho e as nuvens, os itens acompanham root). Itens que
        /// nao podem fundir sem perda (material nulo ou multiplo, filhos,
        /// escala espelhada, renderer desligado/oculto) ficam intactos,
        /// e se a fusao de um grupo falhar (malha nao legivel na CPU,
        /// layout incompativel) os originais daquele grupo sobrevivem:
        /// fundir nunca pode apagar geometria. Retorna quantos
        /// renderizadores sobraram.
        /// </summary>
        public static int CombineStatic(Transform root, string name,
            List<GameObject> items, bool castShadow, bool receiveShadow)
        {
            if (root == null || items == null || items.Count == 0) return 0;
            var groups = new List<CombineGroup>();
            var seen = new HashSet<GameObject>();
            var layoutCache = new Dictionary<Mesh, int>();
            foreach (var item in items)
            {
                if (item == null || !seen.Add(item)) continue;
                if (item.transform == root || item.transform.childCount > 0)
                    continue; // destruir o original levaria os filhos junto
                if (!item.activeInHierarchy) continue;
                var filter = item.GetComponent<MeshFilter>();
                var renderer = item.GetComponent<MeshRenderer>();
                if (filter == null || renderer == null || !renderer.enabled
                    || filter.sharedMesh == null
                    || filter.sharedMesh.vertexCount == 0)
                    continue;
                // Material nulo quebraria o agrupamento; multiplo perderia
                // as submalhas alem da primeira. Nos dois casos, nao funde.
                if (renderer.sharedMaterial == null
                    || renderer.sharedMaterials == null
                    || renderer.sharedMaterials.Length != 1)
                    continue;
                // Escala espelhada inverte a orientacao dos triangulos ao
                // assar a matriz; melhor deixar o objeto como esta.
                Vector3 lossy = item.transform.lossyScale;
                if (lossy.x < 0f || lossy.y < 0f || lossy.z < 0f) continue;
                int layout = LayoutOf(filter.sharedMesh, layoutCache);
                CombineGroup group = null;
                foreach (var candidate in groups)
                    if (candidate.Material == renderer.sharedMaterial
                        && candidate.Layout == layout)
                    {
                        group = candidate;
                        break;
                    }
                if (group == null)
                {
                    group = new CombineGroup
                    {
                        Material = renderer.sharedMaterial,
                        Layout = layout,
                    };
                    groups.Add(group);
                }
                var instance = new CombineInstance();
                instance.mesh = filter.sharedMesh;
                instance.subMeshIndex = 0;
                instance.transform =
                    root.worldToLocalMatrix * item.transform.localToWorldMatrix;
                group.Instances.Add(instance);
                group.Items.Add(item);
                group.VertexCount += filter.sharedMesh.vertexCount;
            }
            int created = 0;
            var combined = new List<GameObject>();
            foreach (var group in groups)
            {
                var mesh = new Mesh();
                mesh.name = name;
                // Indice de 32 bits so quando a malha fundida pede
                if (group.VertexCount > 65000)
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.CombineMeshes(group.Instances.ToArray(), true, true);
                // CombineMeshes ignora em silencio instancia cuja malha
                // nao e legivel na CPU: se nao entraram todos os vertices,
                // descarta a fusao e mantem os originais desenhando.
                if (mesh.vertexCount != group.VertexCount)
                {
                    Object.Destroy(mesh);
                    continue;
                }
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.layer = group.Items[0].layer;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = group.Material;
                renderer.sortingOrder =
                    group.Items[0].GetComponent<MeshRenderer>().sortingOrder;
                renderer.shadowCastingMode = castShadow
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = receiveShadow;
                combined.AddRange(group.Items);
                created++;
            }
            foreach (var item in combined)
            {
                item.SetActive(false);
                Object.Destroy(item);
            }
            return created;
        }

        public static GameObject Prim(PrimitiveType type, string name, Transform parent,
            Vector3 localPos, Vector3 localScale, Color color, Vector3 localEuler = default(Vector3))
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }

        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3 euler = default(Vector3))
        {
            return Prim(PrimitiveType.Cube, name, parent, pos, scale, color, euler);
        }

        /// <summary>
        /// Caixa chanfrada de brinquedo (podio, banco, floreira, placa,
        /// cerca viva quadrada): quinas cortadas pegam um fio de luz do
        /// sol em vez da aresta dura de primitiva. O chanfro mira ~0.12m
        /// no mundo em cada eixo (limitado a 30% do lado), entao banco
        /// comprido e degrau fino nao viram piramide. Malha unitaria em
        /// cache por chanfro quantizado; UV/normais no mesmo layout da
        /// caixa/esfera/cone, entao entra no CombineStatic com eles.
        /// </summary>
        public static GameObject RoundedBox(string name, Transform parent,
            Vector3 pos, Vector3 scale, Color color,
            Vector3 euler = default(Vector3))
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = RoundedBoxMesh(scale);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }

        static float ChamferFor(float size)
        {
            // Fracao unitaria do corte: 0.12m no mundo, entre 2% e 30%
            // do lado (peca fina nao perde a face plana).
            return Mathf.Clamp(0.12f / Mathf.Max(0.05f, size), 0.004f, 0.30f);
        }

        static Mesh RoundedBoxMesh(Vector3 scale)
        {
            // Quantizacao fina (0,005): peca comprida tem chanfro
            // unitario minusculo e nao pode arredondar para zero
            float cx = Mathf.Round(ChamferFor(scale.x) * 200f) / 200f;
            float cy = Mathf.Round(ChamferFor(scale.y) * 200f) / 200f;
            float cz = Mathf.Round(ChamferFor(scale.z) * 200f) / 200f;
            string key = cx + "|" + cy + "|" + cz;
            Mesh cached;
            if (RoundedBoxCache.TryGetValue(key, out cached) && cached != null)
                return cached;
            var chamfer = new Vector3(cx, cy, cz);
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            // 6 faces planas, 12 quinas chanfradas, 8 cantos triangulares.
            // A orientacao de cada face e decidida pelo sinal do produto
            // escalar normal x centroide (solido convexo centrado na
            // origem): impossivel montar face virada para dentro.
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int u = (axis + 1) % 3;
                    int v = (axis + 2) % 3;
                    var quad = new Vector3[4];
                    int idx = 0;
                    for (int su = -1; su <= 1; su += 2)
                        for (int sv = -1; sv <= 1; sv += 2)
                        {
                            var pt = Vector3.zero;
                            pt[axis] = sign * 0.5f;
                            pt[u] = su * (0.5f - chamfer[u]);
                            pt[v] = sv * (0.5f - chamfer[v]);
                            quad[idx++] = pt;
                        }
                    // ordem (u-,v-)(u-,v+)(u+,v+)(u+,v-) ao redor da face
                    AddChamferFace(verts, normals, uvs, tris,
                        new[] { quad[0], quad[1], quad[3], quad[2] }, u, v);
                }
            for (int a = 0; a < 3; a++)
                for (int b = a + 1; b < 3; b++)
                {
                    int t = 3 - a - b; // eixo ao longo da quina
                    for (int sa = -1; sa <= 1; sa += 2)
                        for (int sb = -1; sb <= 1; sb += 2)
                        {
                            var quad = new Vector3[4];
                            int idx = 0;
                            for (int st = -1; st <= 1; st += 2)
                            {
                                var pa = Vector3.zero;
                                pa[a] = sa * 0.5f;
                                pa[b] = sb * (0.5f - chamfer[b]);
                                pa[t] = st * (0.5f - chamfer[t]);
                                quad[idx++] = pa;
                                var pb = Vector3.zero;
                                pb[a] = sa * (0.5f - chamfer[a]);
                                pb[b] = sb * 0.5f;
                                pb[t] = st * (0.5f - chamfer[t]);
                                quad[idx++] = pb;
                            }
                            AddChamferFace(verts, normals, uvs, tris,
                                new[] { quad[0], quad[2], quad[3], quad[1] }, t, a);
                        }
                }
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        var tri = new[]
                        {
                            new Vector3(sx * 0.5f, sy * (0.5f - cy), sz * (0.5f - cz)),
                            new Vector3(sx * (0.5f - cx), sy * 0.5f, sz * (0.5f - cz)),
                            new Vector3(sx * (0.5f - cx), sy * (0.5f - cy), sz * 0.5f),
                        };
                        AddChamferFace(verts, normals, uvs, tris, tri, 0, 1);
                    }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents(); // normal map pede tangentes
            mesh.RecalculateBounds();
            RoundedBoxCache[key] = mesh;
            return mesh;
        }

        static void AddChamferFace(List<Vector3> verts, List<Vector3> normals,
            List<Vector2> uvs, List<int> tris, Vector3[] points,
            int uvAxisU, int uvAxisV)
        {
            Vector3 normal = Vector3.Cross(points[1] - points[0],
                points[2] - points[1]);
            Vector3 centroid = Vector3.zero;
            foreach (var pt in points) centroid += pt;
            centroid /= points.Length;
            if (Vector3.Dot(normal, centroid) < 0f)
                System.Array.Reverse(points);
            normal = Vector3.Cross(points[1] - points[0],
                points[2] - points[1]).normalized;
            int baseIdx = verts.Count;
            foreach (var pt in points)
            {
                verts.Add(pt);
                normals.Add(normal);
                uvs.Add(new Vector2(pt[uvAxisU] + 0.5f, pt[uvAxisV] + 0.5f));
            }
            tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
            if (points.Length == 4)
            {
                tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
            }
        }

        public static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = SphereMesh();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }

        // Esfera de diametro 1 com 16x11 segmentos (~320 tris contra ~768
        // da primitiva), normais suaves: o brinquedo continua redondinho.
        static Mesh SphereMesh()
        {
            if (_sphereMesh != null) return _sphereMesh;
            const int lon = 16, lat = 11;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int j = 0; j <= lat; j++)
            {
                float v = j / (float)lat;
                float phi = v * Mathf.PI; // 0 no topo
                for (int i = 0; i <= lon; i++)
                {
                    float u = i / (float)lon;
                    float theta = u * Mathf.PI * 2f;
                    var n = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta));
                    verts.Add(n * 0.5f);
                    normals.Add(n);
                    uvs.Add(new Vector2(u, 1f - v));
                }
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int a = j * (lon + 1) + i;
                    int b = a + lon + 1;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents(); // normal map pede tangentes
            mesh.RecalculateBounds();
            _sphereMesh = mesh;
            return mesh;
        }

        public static GameObject Cylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3 euler = default(Vector3))
        {
            return Prim(PrimitiveType.Cylinder, name, parent, pos, scale, color, euler);
        }

        public static GameObject Capsule(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3 euler = default(Vector3))
        {
            return Prim(PrimitiveType.Capsule, name, parent, pos, scale, color, euler);
        }

        /// <summary>Troca o material de um objeto criado pelas primitivas acima.</summary>
        public static GameObject WithMaterial(GameObject go, Material material)
        {
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Cone low-poly gerado por codigo (orelhas, montanhas, telhados).</summary>
        public static GameObject Cone(string name, Transform parent, Vector3 pos, float radius, float height, Color color, int segments = 10)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            radius = Mathf.Max(0.1f, Mathf.Round(radius * 5f) / 5f);
            height = Mathf.Max(0.2f, Mathf.Round(height * 5f) / 5f);
            string coneKey = segments + "|" + radius + "|" + height;
            Mesh cached;
            if (ConeCache.TryGetValue(coneKey, out cached) && cached != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = cached;
                var cachedRenderer = go.AddComponent<MeshRenderer>();
                cachedRenderer.sharedMaterial = Mat(color);
                cachedRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                cachedRenderer.receiveShadows = true;
                return go;
            }
            // Vertices duplicados por segmento: UV continuo ao redor
            // (u da a volta, v sobe) para a textura de telha assentar
            // no telhado conico sem costura esticada, e normais suaves
            // calculadas a mao (RecalculateNormals com vertice
            // duplicado achataria cada faceta; orelha/montanha/telhado
            // de brinquedo pedem curva macia).
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float slope = radius / Mathf.Max(0.01f, height);
            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
                float am = (a0 + a1) * 0.5f;
                var p0 = new Vector3(Mathf.Cos(a0) * radius, -height * 0.5f, Mathf.Sin(a0) * radius);
                var p1 = new Vector3(Mathf.Cos(a1) * radius, -height * 0.5f, Mathf.Sin(a1) * radius);
                var n0 = new Vector3(Mathf.Cos(a0), slope, Mathf.Sin(a0)).normalized;
                var n1 = new Vector3(Mathf.Cos(a1), slope, Mathf.Sin(a1)).normalized;
                var nm = new Vector3(Mathf.Cos(am), slope + 0.35f, Mathf.Sin(am)).normalized;
                int b = verts.Count;
                verts.Add(new Vector3(0f, height * 0.5f, 0f)); normals.Add(nm);
                uvs.Add(new Vector2((i + 0.5f) / segments, 1f));
                verts.Add(p1); normals.Add(n1); uvs.Add(new Vector2((i + 1f) / segments, 0f));
                verts.Add(p0); normals.Add(n0); uvs.Add(new Vector2(i / (float)segments, 0f));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                // Tampa da base com normais proprias (para baixo)
                verts.Add(new Vector3(0f, -height * 0.5f, 0f)); normals.Add(Vector3.down);
                uvs.Add(new Vector2(0.5f, 0.5f));
                verts.Add(p0); normals.Add(Vector3.down); uvs.Add(new Vector2(i / (float)segments, 0f));
                verts.Add(p1); normals.Add(Vector3.down); uvs.Add(new Vector2((i + 1f) / segments, 0f));
                tris.Add(b + 3); tris.Add(b + 4); tris.Add(b + 5);
            }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents(); // normal map pede tangentes
            mesh.RecalculateBounds();
            ConeCache[coneKey] = mesh;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }
    }

    /// <summary>
    /// Animacao de materiais compartilhados num Update so, sem alocacao
    /// por frame: pulso emissivo (luzinhas do portal, globos, janelas),
    /// rolagem de UV + brilho da agua do laguinho e balanco de UV das
    /// copas. Cada sistema registra o SEU material (unico ou de cache
    /// exclusivo dele); nada aqui toca material de kart/item. Registro
    /// duplicado do mesmo material+tipo e ignorado, entao remontar a
    /// pista nao empilha entradas.
    /// </summary>
    public class MaterialAnimator : MonoBehaviour
    {
        const int KindEmissive = 0;
        const int KindWater = 1;
        const int KindUvSway = 2;

        class Entry
        {
            public Material Mat;
            public int Kind;
            public Color BaseColor;
            public float BaseIntensity;
            public float Amplitude;
            public float Speed;
            public float Phase;
            public Vector2 Scroll;
            public float BaseGloss;
        }

        static readonly List<Entry> Entries = new List<Entry>();
        static MaterialAnimator _instance;

        static void EnsureInstance()
        {
            if (_instance != null) return;
            var go = new GameObject("AnimadorMateriais");
            _instance = go.AddComponent<MaterialAnimator>();
            Object.DontDestroyOnLoad(go);
        }

        static void Register(Entry entry)
        {
            if (entry.Mat == null) return;
            foreach (var existing in Entries)
                if (existing.Mat == entry.Mat && existing.Kind == entry.Kind)
                    return;
            Entries.Add(entry);
            EnsureInstance();
        }

        /// <summary>Pulso quente gentil: amplitude e fracao da intensidade.</summary>
        public static void RegisterEmissivePulse(Material mat, Color color,
            float intensity, float amplitude, float speed, float phase)
        {
            Register(new Entry
            {
                Mat = mat, Kind = KindEmissive, BaseColor = color,
                BaseIntensity = intensity, Amplitude = amplitude,
                Speed = speed, Phase = phase,
            });
        }

        /// <summary>Agua: UV rola devagar e o gloss respira (faisca do sol).</summary>
        public static void RegisterWater(Material mat, Vector2 scrollPerSecond,
            float baseGloss, float glossAmplitude, float speed)
        {
            Register(new Entry
            {
                Mat = mat, Kind = KindWater, Scroll = scrollPerSecond,
                BaseGloss = baseGloss, Amplitude = glossAmplitude,
                Speed = speed,
            });
        }

        /// <summary>Balanco de folhagem: offset de UV oscilando um fio.</summary>
        public static void RegisterUvSway(Material mat, float amplitude,
            float speed, float phase)
        {
            Register(new Entry
            {
                Mat = mat, Kind = KindUvSway, Amplitude = amplitude,
                Speed = speed, Phase = phase,
            });
        }

        void Update()
        {
            float t = Time.time;
            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                var e = Entries[i];
                if (e.Mat == null)
                {
                    Entries.RemoveAt(i);
                    continue;
                }
                if (e.Kind == KindEmissive)
                {
                    // Dois senos desencontrados: brilho de lampada de
                    // verdade, nao metronomo. Amplitude contida pelo
                    // chamador (dia claro: aceso, nunca neon piscante).
                    float wave = Mathf.Sin(t * e.Speed + e.Phase) * 0.7f
                        + Mathf.Sin(t * e.Speed * 2.7f + e.Phase * 1.7f) * 0.3f;
                    float k = 1f + wave * e.Amplitude;
                    e.Mat.SetColor("_EmissionColor",
                        e.BaseColor * (e.BaseIntensity * k));
                }
                else if (e.Kind == KindWater)
                {
                    e.Mat.mainTextureOffset = new Vector2(
                        Mathf.Repeat(t * e.Scroll.x, 1f),
                        Mathf.Repeat(t * e.Scroll.y, 1f));
                    // Normal da agua rola mais rapido e noutra direcao:
                    // duas camadas de ondulacao se cruzando = faisca viva
                    e.Mat.SetTextureOffset("_BumpMap", new Vector2(
                        Mathf.Repeat(t * e.Scroll.x * 1.7f, 1f),
                        Mathf.Repeat(-t * e.Scroll.y * 1.3f, 1f)));
                    e.Mat.SetFloat("_Glossiness", e.BaseGloss
                        + Mathf.Sin(t * e.Speed) * e.Amplitude);
                }
                else
                {
                    e.Mat.mainTextureOffset = new Vector2(
                        Mathf.Sin(t * e.Speed + e.Phase) * e.Amplitude,
                        Mathf.Cos(t * e.Speed * 0.83f + e.Phase)
                            * e.Amplitude * 0.6f);
                }
            }
        }
    }
}
