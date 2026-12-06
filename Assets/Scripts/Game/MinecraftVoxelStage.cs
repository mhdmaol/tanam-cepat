using System.Collections.Generic;
using UnityEngine;

namespace TanamCepat.Game
{
    public class MinecraftVoxelStage : MonoBehaviour
    {
        private class ParticleItem
        {
            public Transform transform;
            public Vector3 velocity;
            public float age;
            public float lifetime;
            public float baseScale;
        }

        private class SlimeHopItem
        {
            public Transform transform;
            public Vector3 basePos;
            public float phase;
        }

        public RenderTexture TargetTexture { get; private set; }

        private Camera _camera;
        private Transform _worldRoot;
        private Transform _cropRoot;
        private Transform _steveRoot;
        private Transform _steveRightArmPivot;
        private Transform _villagerRoot;

        private readonly List<MeshRenderer> _soilRenderers = new List<MeshRenderer>();
        private readonly List<ParticleItem> _particles = new List<ParticleItem>();
        private readonly List<SlimeHopItem> _slimes = new List<SlimeHopItem>();
        private readonly List<Object> _ownedAssets = new List<Object>();

        private Mesh _atlasCubeMesh;
        private Mesh _crossCropMesh;
        private Mesh _quadMesh;

        private Material _matGrass;
        private Material _matDirt;
        private Material _matCoarseDirt;
        private Material _matDrySoil;
        private Material _matWetSoil;
        private Material _matWater;
        private Material _matOakPlank;
        private Material _matOakLog;
        private Material _matCobble;
        private Material _matComposter;
        private Material _matMelonBlock;

        private Material _matSteveSkin;
        private Material _matSteveOverlay;
        private Material _matVillagerSkin;
        private Material _matVillagerCutout;
        private Material _matVillagerBrim;
        private Material _matSlimeSkin;

        private Material _matWheatSick;
        private Material _matWheatHealed;
        private Material _matBerrySick;
        private Material _matBerryHealed;
        private Material _matBeetSick;
        private Material _matBeetHealed;
        private Material _matCarrotSick;
        private Material _matCarrotHealed;
        private Material _matMelonStemSick;
        private Material _matMelonStemHealed;
        private Material _matDandelion;
        private Material _matPoppy;
        private Material _matParticleGlint;
        private Material _matParticleAngry;

        private float _orbitYaw = 0f;
        private float _armSwingTimer = 0f;
        private float _reactionTimer = 0f;
        private bool _reactionWasCorrect = false;
        private bool _built = false;

        public void Initialize()
        {
            if (_built)
                return;

            _built = true;
            gameObject.transform.position = new Vector3(500f, 500f, 0f);

            TargetTexture = new RenderTexture(720, 450, 24, RenderTextureFormat.ARGB32)
            {
                name = "MinecraftClinicStageRT",
                filterMode = FilterMode.Bilinear,
                antiAliasing = 2
            };
            TargetTexture.Create();

            _atlasCubeMesh = BuildThreeCellCubeMesh();
            _crossCropMesh = BuildHashCropMesh();
            _quadMesh = BuildQuadMesh();
            _ownedAssets.Add(_atlasCubeMesh);
            _ownedAssets.Add(_crossCropMesh);
            _ownedAssets.Add(_quadMesh);

            BuildMaterials();
            BuildLightingAndCamera();
            BuildEnvironment();
            BuildCharacters();

            var cropGo = new GameObject("CropRoot");
            cropGo.transform.SetParent(_worldRoot, false);
            _cropRoot = cropGo.transform;

            UpdateCameraTransform();
        }

        public void SetStageActive(bool active)
        {
            if (gameObject != null)
                gameObject.SetActive(active);
        }

        public void AddOrbitYaw(float deltaDegrees)
        {
            _orbitYaw = Mathf.Clamp(_orbitYaw + deltaDegrees, -28f, 28f);
            UpdateCameraTransform();
        }

        public void ResetOrbit()
        {
            _orbitYaw = 0f;
            UpdateCameraTransform();
        }

        public void ShowCase(ClinicVisualPreset preset, bool healed)
        {
            ClearCrops();
            _reactionTimer = 0f;

            SetSoilMaterial(GetSoilMaterial(preset, healed));
            if (_camera != null)
            {
                bool gloomy = !healed && (preset == ClinicVisualPreset.CarrotShade || preset == ClinicVisualPreset.MelonWaterlogged);
                _camera.backgroundColor = gloomy
                    ? new Color32(0x6D, 0x89, 0xA2, 0xFF)
                    : new Color32(0x7B, 0xC2, 0xFA, 0xFF);
            }

            switch (preset)
            {
                case ClinicVisualPreset.CornDrought:
                    BuildCornWheatCrops(healed);
                    break;
                case ClinicVisualPreset.ChiliPests:
                    BuildBerryChiliCrops(healed);
                    break;
                case ClinicVisualPreset.TomatoNutrient:
                    BuildBeetTomatoCrops(healed);
                    break;
                case ClinicVisualPreset.CarrotShade:
                    BuildCarrotCrops(healed);
                    break;
                case ClinicVisualPreset.MelonWaterlogged:
                    BuildMelonCrops(healed);
                    break;
                case ClinicVisualPreset.GrandFinale:
                    BuildGrandFinaleGarden();
                    break;
            }
        }

        public void ShowGameOverMood()
        {
            if (_camera != null)
                _camera.backgroundColor = new Color32(0x5E, 0x49, 0x49, 0xFF);
            TriggerReaction(false);
        }

        public void TriggerReaction(bool isCorrect)
        {
            _reactionWasCorrect = isCorrect;
            _reactionTimer = 1.15f;
            _armSwingTimer = 0.75f;

            int count = isCorrect ? 14 : 9;
            Material particleMat = isCorrect ? _matParticleGlint : _matParticleAngry;

            for (int i = 0; i < count; i++)
            {
                var pGo = new GameObject("McParticle");
                pGo.transform.SetParent(_worldRoot, false);
                pGo.transform.localPosition = new Vector3(
                    Random.Range(-1.15f, 1.15f),
                    Random.Range(0.80f, 1.55f),
                    Random.Range(-1.05f, 1.05f));
                float s = Random.Range(0.24f, 0.38f);
                pGo.transform.localScale = new Vector3(s, s, s);

                var mf = pGo.AddComponent<MeshFilter>();
                mf.sharedMesh = _quadMesh;
                var mr = pGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = particleMat;

                _particles.Add(new ParticleItem
                {
                    transform = pGo.transform,
                    velocity = new Vector3(
                        Random.Range(-0.25f, 0.25f),
                        isCorrect ? Random.Range(1.0f, 1.75f) : Random.Range(0.55f, 1.1f),
                        Random.Range(-0.25f, 0.25f)),
                    age = 0f,
                    lifetime = Random.Range(0.75f, 1.15f),
                    baseScale = s
                });
            }
        }

        private void Update()
        {
            if (!_built)
                return;

            float t = Time.time;

            for (int i = 0; i < _slimes.Count; i++)
            {
                var sl = _slimes[i];
                if (sl.transform == null)
                    continue;
                float hop = Mathf.Abs(Mathf.Sin(t * 4.2f + sl.phase));
                sl.transform.localPosition = sl.basePos + new Vector3(Mathf.Sin(t * 1.4f + sl.phase) * 0.08f, hop * 0.26f, 0f);
                float squash = 1f + (0.12f - hop * 0.18f);
                sl.transform.localScale = new Vector3(0.45f * squash, 0.40f / Mathf.Max(0.84f, squash), 0.45f * squash);
            }

            if (_armSwingTimer > 0f)
            {
                _armSwingTimer = Mathf.Max(0f, _armSwingTimer - Time.deltaTime);
                if (_steveRightArmPivot != null)
                {
                    float swing = Mathf.Sin((0.75f - _armSwingTimer) * 16f) * 48f;
                    _steveRightArmPivot.localEulerAngles = new Vector3(-35f + swing, 0f, 0f);
                }
            }
            else if (_steveRightArmPivot != null)
            {
                _steveRightArmPivot.localEulerAngles = new Vector3(Mathf.Sin(t * 2.1f) * 5f, 0f, 0f);
            }

            if (_reactionTimer > 0f)
            {
                _reactionTimer = Mathf.Max(0f, _reactionTimer - Time.deltaTime);
                if (_reactionWasCorrect)
                {
                    float bounce = Mathf.Abs(Mathf.Sin(t * 8f)) * 0.14f;
                    if (_villagerRoot != null)
                        _villagerRoot.localPosition = new Vector3(-2.08f, bounce, -0.35f);
                    if (_steveRoot != null)
                        _steveRoot.localPosition = new Vector3(2.08f, bounce * 0.7f, -0.35f);
                }
                else
                {
                    float shake = Mathf.Sin(t * 28f) * 5f;
                    if (_villagerRoot != null)
                        _villagerRoot.localEulerAngles = new Vector3(0f, 24f + shake, 0f);
                }
            }
            else
            {
                if (_villagerRoot != null)
                {
                    _villagerRoot.localPosition = new Vector3(-2.08f, Mathf.Sin(t * 1.8f) * 0.02f, -0.35f);
                    _villagerRoot.localEulerAngles = new Vector3(0f, 24f, 0f);
                }
                if (_steveRoot != null)
                    _steveRoot.localPosition = new Vector3(2.08f, Mathf.Sin(t * 2.0f + 1f) * 0.02f, -0.35f);
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.age += Time.deltaTime;
                if (p.age >= p.lifetime || p.transform == null)
                {
                    if (p.transform != null)
                        Destroy(p.transform.gameObject);
                    _particles.RemoveAt(i);
                    continue;
                }

                p.transform.localPosition += p.velocity * Time.deltaTime;
                if (_camera != null)
                    p.transform.rotation = _camera.transform.rotation;
                float remain = 1f - (p.age / p.lifetime);
                float sc = p.baseScale * remain;
                p.transform.localScale = new Vector3(sc, sc, sc);
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                if (_particles[i].transform != null)
                    Destroy(_particles[i].transform.gameObject);
            }
            _particles.Clear();

            if (_camera != null)
                _camera.targetTexture = null;

            if (TargetTexture != null)
            {
                TargetTexture.Release();
                Destroy(TargetTexture);
                TargetTexture = null;
            }

            for (int i = 0; i < _ownedAssets.Count; i++)
            {
                if (_ownedAssets[i] != null)
                    Destroy(_ownedAssets[i]);
            }
            _ownedAssets.Clear();
        }

        private void BuildLightingAndCamera()
        {
            var worldGo = new GameObject("WorldRoot");
            worldGo.transform.SetParent(transform, false);
            _worldRoot = worldGo.transform;

            var camGo = new GameObject("StageCamera");
            camGo.transform.SetParent(transform, false);
            _camera = camGo.AddComponent<Camera>();
            _camera.fieldOfView = 33f;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = 45f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(0x7B, 0xC2, 0xFA, 0xFF);
            _camera.targetTexture = TargetTexture;

            var keyLightGo = new GameObject("SunKeyLight");
            keyLightGo.transform.SetParent(transform, false);
            keyLightGo.transform.localPosition = new Vector3(5.5f, 8.8f, -5.8f);
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.range = 42f;
            keyLight.intensity = 2.15f;
            keyLight.color = new Color32(0xFF, 0xF8, 0xE6, 0xFF);

            var fillLightGo = new GameObject("SkyFillLight");
            fillLightGo.transform.SetParent(transform, false);
            fillLightGo.transform.localPosition = new Vector3(-6.0f, 6.2f, -4.8f);
            var fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.range = 42f;
            fillLight.intensity = 1.35f;
            fillLight.color = new Color32(0xDA, 0xEE, 0xFF, 0xFF);
        }

        private void UpdateCameraTransform()
        {
            if (_camera == null)
                return;

            Vector3 target = transform.position + new Vector3(0f, 0.94f, 0f);
            Quaternion rot = Quaternion.Euler(22f, _orbitYaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -7.25f);
            _camera.transform.position = target + offset;
            _camera.transform.LookAt(target);
        }

        private void BuildEnvironment()
        {
            // 7x7 Grass + Cobblestone courtyard
            for (int x = -3; x <= 3; x++)
            {
                for (int z = -3; z <= 3; z++)
                {
                    bool isPath = z == -3 && Mathf.Abs(x) <= 1;
                    Material baseMat = isPath ? _matCobble : _matGrass;
                    var block = CreateAtlasBlock($"Ground_{x}_{z}", _worldRoot, baseMat);
                    block.transform.localPosition = new Vector3(x, -0.5f, z);
                }
            }

            // Oak Planks & Oak Log raised border around 3x3 garden bed
            for (int x = -2; x <= 2; x++)
            {
                for (int z = -2; z <= 2; z++)
                {
                    if (Mathf.Abs(x) <= 1 && Mathf.Abs(z) <= 1)
                        continue;

                    bool corner = Mathf.Abs(x) == 2 && Mathf.Abs(z) == 2;
                    if (!corner && z == -2 && Mathf.Abs(x) <= 1)
                    {
                        var step = CreateAtlasBlock($"Step_{x}_{z}", _worldRoot, _matOakPlank);
                        step.transform.localPosition = new Vector3(x, 0.14f, z);
                        step.transform.localScale = new Vector3(1f, 0.28f, 1f);
                        continue;
                    }

                    Material frameMat = corner ? _matOakLog : _matOakPlank;
                    var border = CreateAtlasBlock($"Border_{x}_{z}", _worldRoot, frameMat);
                    border.transform.localPosition = new Vector3(x, 0.22f, z);
                    border.transform.localScale = new Vector3(1f, 0.44f, 1f);
                }
            }

            // Real Minecraft Composter block & Water channel on the side
            var composter = CreateAtlasBlock("Composter", _worldRoot, _matComposter);
            composter.transform.localPosition = new Vector3(-2.2f, 0.36f, 1.35f);
            composter.transform.localScale = new Vector3(0.72f, 0.72f, 0.72f);

            var trough = CreateAtlasBlock("WaterChannel", _worldRoot, _matWater);
            trough.transform.localPosition = new Vector3(2.2f, 0.20f, 1.35f);
            trough.transform.localScale = new Vector3(0.78f, 0.36f, 0.78f);

            // Central 3x3 Farmland soil bed (top at y = 0.46f)
            _soilRenderers.Clear();
            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    var soil = CreateAtlasBlock($"Soil_{x}_{z}", _worldRoot, _matDrySoil);
                    soil.transform.localPosition = new Vector3(x, 0.23f, z);
                    soil.transform.localScale = new Vector3(1f, 0.46f, 1f);
                    _soilRenderers.Add(soil.GetComponent<MeshRenderer>());
                }
            }

            // Corner posts + flowers using real MCprep dandelion & poppy
            BuildCornerPost(new Vector3(-2.65f, 0f, 2.55f));
            BuildCornerPost(new Vector3(2.65f, 0f, 2.55f));
            BuildCrossFlower(new Vector3(-2.75f, 0.28f, -1.95f), _matDandelion, 0.56f);
            BuildCrossFlower(new Vector3(2.75f, 0.28f, -2.05f), _matPoppy, 0.56f);
            BuildCrossFlower(new Vector3(2.75f, 0.28f, 1.95f), _matDandelion, 0.52f);
        }

        private void BuildCornerPost(Vector3 pos)
        {
            var post = CreateAtlasBlock("FencePost", _worldRoot, _matOakLog);
            post.transform.localPosition = pos + new Vector3(0f, 0.65f, 0f);
            post.transform.localScale = new Vector3(0.32f, 1.3f, 0.32f);

            var cap = CreateAtlasBlock("PostCap", _worldRoot, _matOakPlank);
            cap.transform.localPosition = pos + new Vector3(0f, 1.40f, 0f);
            cap.transform.localScale = new Vector3(0.38f, 0.20f, 0.38f);
        }

        private void BuildCrossFlower(Vector3 center, Material mat, float scale)
        {
            var go = new GameObject("Flower");
            go.transform.SetParent(_worldRoot, false);
            go.transform.localPosition = center;
            go.transform.localScale = new Vector3(scale, scale, scale);
            go.AddComponent<MeshFilter>().sharedMesh = _crossCropMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private void BuildCharacters()
        {
            const float px = 0.056f; // 1 Minecraft pixel = 0.056m (player ~1.79m tall)

            // Pak Tani Villager (Left) using authentic MCprep + Farmer UV skin (64x64)
            var vGo = new GameObject("PakTaniVillager");
            vGo.transform.SetParent(_worldRoot, false);
            vGo.transform.localPosition = new Vector3(-2.08f, 0f, -0.35f);
            vGo.transform.localEulerAngles = new Vector3(0f, 24f, 0f);
            _villagerRoot = vGo.transform;

            AddMcBoxPart("VLegL", _villagerRoot, _matVillagerSkin, 0, 22, 4, 12, 4, 64, 64, new Vector3(-2f * px, 6f * px, 0f), px);
            AddMcBoxPart("VLegR", _villagerRoot, _matVillagerSkin, 0, 22, 4, 12, 4, 64, 64, new Vector3(2f * px, 6f * px, 0f), px);
            AddMcBoxPart("VRobe", _villagerRoot, _matVillagerSkin, 0, 38, 8, 18, 6, 64, 64, new Vector3(0f, 15f * px, 0f), px);
            AddMcBoxPart("VArmL", _villagerRoot, _matVillagerSkin, 44, 22, 4, 8, 4, 64, 64, new Vector3(-6f * px, 20f * px, -1f * px), px);
            AddMcBoxPart("VArmR", _villagerRoot, _matVillagerSkin, 44, 22, 4, 8, 4, 64, 64, new Vector3(6f * px, 20f * px, -1f * px), px);
            AddMcBoxPart("VForearms", _villagerRoot, _matVillagerSkin, 40, 38, 8, 4, 4, 64, 64, new Vector3(0f, 16.5f * px, -3f * px), px);

            // Villager head + farmer hat crown + wide woven straw brim
            AddMcBoxPart("VHead", _villagerRoot, _matVillagerSkin, 0, 0, 8, 10, 8, 64, 64, new Vector3(0f, 29f * px, 0f), px);
            AddMcBoxPart("VHatCrown", _villagerRoot, _matVillagerCutout, 32, 0, 8, 10, 8, 64, 64, new Vector3(0f, 29.2f * px, 0f), px * 1.08f);
            AddMcBoxPart("VNose", _villagerRoot, _matVillagerSkin, 24, 0, 2, 4, 2, 64, 64, new Vector3(0f, 26f * px, -5f * px), px);

            // Straw Hat Brim horizontal cutout quad using (x=30..45, yTop=47..62)
            var brimGo = new GameObject("FarmerHatBrim");
            brimGo.transform.SetParent(_villagerRoot, false);
            brimGo.transform.localPosition = new Vector3(0f, 31.2f * px, 0f);
            brimGo.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            brimGo.transform.localScale = new Vector3(16f * px, 16f * px, 1f);
            var brimMesh = BuildSubQuadMesh(30f / 64f, 46f / 64f, 1f - 63f / 64f, 1f - 47f / 64f);
            _ownedAssets.Add(brimMesh);
            brimGo.AddComponent<MeshFilter>().sharedMesh = brimMesh;
            brimGo.AddComponent<MeshRenderer>().sharedMaterial = _matVillagerBrim;

            // Steve (Right) using authentic MCprep Steve 64x64 UV skin
            var sGo = new GameObject("Steve");
            sGo.transform.SetParent(_worldRoot, false);
            sGo.transform.localPosition = new Vector3(2.08f, 0f, -0.35f);
            sGo.transform.localEulerAngles = new Vector3(0f, -24f, 0f);
            _steveRoot = sGo.transform;

            AddMcBoxPart("SLegR", _steveRoot, _matSteveSkin, 0, 16, 4, 12, 4, 64, 64, new Vector3(-2f * px, 6f * px, 0f), px);
            AddMcBoxPart("SLegL", _steveRoot, _matSteveSkin, 16, 48, 4, 12, 4, 64, 64, new Vector3(2f * px, 6f * px, 0f), px);
            AddMcBoxPart("SBody", _steveRoot, _matSteveSkin, 16, 16, 8, 12, 4, 64, 64, new Vector3(0f, 18f * px, 0f), px);
            AddMcBoxPart("SArmL", _steveRoot, _matSteveSkin, 32, 48, 4, 12, 4, 64, 64, new Vector3(6f * px, 18f * px, 0f), px);

            var armPivotGo = new GameObject("SArmRPivot");
            armPivotGo.transform.SetParent(_steveRoot, false);
            armPivotGo.transform.localPosition = new Vector3(-6f * px, 22f * px, 0f);
            _steveRightArmPivot = armPivotGo.transform;
            AddMcBoxPart("SArmR", _steveRightArmPivot, _matSteveSkin, 40, 16, 4, 12, 4, 64, 64, new Vector3(0f, -4f * px, 0f), px);

            AddMcBoxPart("SHead", _steveRoot, _matSteveSkin, 0, 0, 8, 8, 8, 64, 64, new Vector3(0f, 28f * px, 0f), px);
            AddMcBoxPart("SHatOverlay", _steveRoot, _matSteveOverlay, 32, 0, 8, 8, 8, 64, 64, new Vector3(0f, 28f * px, 0f), px * 1.07f);
        }

        private GameObject AddMcBoxPart(
            string name,
            Transform parent,
            Material mat,
            int u,
            int vTop,
            int bw,
            int bh,
            int bd,
            int texW,
            int texH,
            Vector3 localPos,
            float pixelScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(bw * pixelScale, bh * pixelScale, bd * pixelScale);

            var mesh = BuildMinecraftBoxMesh(u, vTop, bw, bh, bd, texW, texH);
            _ownedAssets.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private void ClearCrops()
        {
            _slimes.Clear();
            if (_cropRoot == null)
                return;

            for (int i = _cropRoot.childCount - 1; i >= 0; i--)
                Destroy(_cropRoot.GetChild(i).gameObject);
        }

        private void SetSoilMaterial(Material mat)
        {
            for (int i = 0; i < _soilRenderers.Count; i++)
            {
                if (_soilRenderers[i] != null)
                    _soilRenderers[i].sharedMaterial = mat;
            }
        }

        private Material GetSoilMaterial(ClinicVisualPreset preset, bool healed)
        {
            if (healed || preset == ClinicVisualPreset.GrandFinale)
                return _matWetSoil;

            switch (preset)
            {
                case ClinicVisualPreset.CornDrought:
                    return _matDrySoil;
                case ClinicVisualPreset.TomatoNutrient:
                    return _matCoarseDirt;
                case ClinicVisualPreset.MelonWaterlogged:
                    return _matWater;
                default:
                    return _matDirt;
            }
        }

        private void BuildCornWheatCrops(bool healed)
        {
            Material cropMat = healed ? _matWheatHealed : _matWheatSick;
            float size = healed ? 0.92f : 0.72f;
            float y = 0.46f + size * 0.5f;

            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (!healed && (x + z) % 2 != 0)
                        continue;

                    var go = new GameObject($"Wheat_{x}_{z}");
                    go.transform.SetParent(_cropRoot, false);
                    go.transform.localPosition = new Vector3(x, y, z);
                    go.transform.localScale = new Vector3(size, size, size);
                    go.AddComponent<MeshFilter>().sharedMesh = _crossCropMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = cropMat;
                }
            }
        }

        private void BuildBerryChiliCrops(bool healed)
        {
            Material cropMat = healed ? _matBerryHealed : _matBerrySick;
            float size = healed ? 0.88f : 0.68f;
            float y = 0.46f + size * 0.5f;

            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (!healed && Mathf.Abs(x) == 0 && Mathf.Abs(z) == 1)
                        continue;

                    var go = new GameObject($"Bush_{x}_{z}");
                    go.transform.SetParent(_cropRoot, false);
                    go.transform.localPosition = new Vector3(x, y, z);
                    go.transform.localScale = new Vector3(size, size, size);
                    go.AddComponent<MeshFilter>().sharedMesh = _crossCropMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = cropMat;
                }
            }

            if (!healed)
            {
                SpawnMinecraftSlime(new Vector3(-0.45f, 0.68f, -0.45f), 0f);
                SpawnMinecraftSlime(new Vector3(0.55f, 0.68f, 0.35f), 1.9f);
            }
        }

        private void SpawnMinecraftSlime(Vector3 basePos, float phase)
        {
            var slimeGo = new GameObject("McSlime");
            slimeGo.transform.SetParent(_cropRoot, false);
            slimeGo.transform.localPosition = basePos;

            float unit = 1f / 8f;
            AddMcBoxPart("SlimeOuter", slimeGo.transform, _matSlimeSkin, 0, 0, 8, 8, 8, 64, 32, Vector3.zero, unit);
            _slimes.Add(new SlimeHopItem { transform = slimeGo.transform, basePos = basePos, phase = phase });
        }

        private void BuildBeetTomatoCrops(bool healed)
        {
            Material cropMat = healed ? _matBeetHealed : _matBeetSick;
            float size = healed ? 0.88f : 0.64f;
            float y = 0.46f + size * 0.5f;

            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    var go = new GameObject($"Crop_{x}_{z}");
                    go.transform.SetParent(_cropRoot, false);
                    go.transform.localPosition = new Vector3(x, y, z);
                    go.transform.localScale = new Vector3(size, size, size);
                    go.AddComponent<MeshFilter>().sharedMesh = _crossCropMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = cropMat;
                }
            }
        }

        private void BuildCarrotCrops(bool healed)
        {
            if (!healed)
            {
                for (int x = -1; x <= 1; x++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        var roof = CreateAtlasBlock($"ShadeRoof_{x}_{z}", _cropRoot, _matOakPlank);
                        roof.transform.localPosition = new Vector3(x, 1.84f, z);
                        roof.transform.localScale = new Vector3(1f, 0.24f, 1f);
                    }
                }

                for (int sx = -1; sx <= 1; sx += 2)
                {
                    var p = CreateAtlasBlock($"Pillar_{sx}", _cropRoot, _matOakLog);
                    p.transform.localPosition = new Vector3(sx * 1.25f, 1.15f, 1.25f);
                    p.transform.localScale = new Vector3(0.22f, 1.35f, 0.22f);
                }
            }

            Material cropMat = healed ? _matCarrotHealed : _matCarrotSick;
            float size = healed ? 0.86f : 0.66f;
            float y = 0.46f + size * 0.5f;

            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    var go = new GameObject($"Carrot_{x}_{z}");
                    go.transform.SetParent(_cropRoot, false);
                    go.transform.localPosition = new Vector3(x, y, z);
                    go.transform.localScale = new Vector3(size, size, size);
                    go.AddComponent<MeshFilter>().sharedMesh = _crossCropMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = cropMat;
                }
            }
        }

        private void BuildMelonCrops(bool healed)
        {
            if (!healed)
            {
                for (int x = -1; x <= 1; x++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        var puddle = CreateAtlasBlock($"Flood_{x}_{z}", _cropRoot, _matWater);
                        puddle.transform.localPosition = new Vector3(x, 0.51f, z);
                        puddle.transform.localScale = new Vector3(0.98f, 0.12f, 0.98f);
                    }
                }

                var stemGo = new GameObject("SickStem");
                stemGo.transform.SetParent(_cropRoot, false);
                stemGo.transform.localPosition = new Vector3(0f, 0.82f, 0f);
                stemGo.transform.localScale = new Vector3(0.70f, 0.56f, 0.70f);
                stemGo.AddComponent<MeshFilter>().sharedMesh = _crossCropMesh;
                stemGo.AddComponent<MeshRenderer>().sharedMaterial = _matMelonStemSick;
            }
            else
            {
                var melonMain = CreateAtlasBlock("MinecraftMelon", _cropRoot, _matMelonBlock);
                melonMain.transform.localPosition = new Vector3(0f, 0.84f, 0f);
                melonMain.transform.localScale = new Vector3(0.76f, 0.76f, 0.76f);

                var melonSide = CreateAtlasBlock("MinecraftMelon2", _cropRoot, _matMelonBlock);
                melonSide.transform.localPosition = new Vector3(-0.88f, 0.76f, -0.58f);
                melonSide.transform.localScale = new Vector3(0.60f, 0.60f, 0.60f);

                var stemGo = new GameObject("HealthyStem");
                stemGo.transform.SetParent(_cropRoot, false);
                stemGo.transform.localPosition = new Vector3(0.75f, 0.84f, 0f);
                stemGo.transform.localScale = new Vector3(0.72f, 0.72f, 0.72f);
                stemGo.AddComponent<MeshFilter>().sharedMesh = _crossCropMesh;
                stemGo.AddComponent<MeshRenderer>().sharedMaterial = _matMelonStemHealed;
            }
        }

        private void BuildGrandFinaleGarden()
        {
            var melon = CreateAtlasBlock("FinaleMelon", _cropRoot, _matMelonBlock);
            melon.transform.localPosition = new Vector3(0f, 0.84f, 0f);
            melon.transform.localScale = new Vector3(0.76f, 0.76f, 0.76f);

            PlaceCropAt(new Vector3(-1f, 0.90f, 1f), _matWheatHealed, 0.88f);
            PlaceCropAt(new Vector3(1f, 0.90f, 1f), _matWheatHealed, 0.88f);
            PlaceCropAt(new Vector3(-1f, 0.88f, -1f), _matCarrotHealed, 0.84f);
            PlaceCropAt(new Vector3(1f, 0.88f, -1f), _matBerryHealed, 0.84f);
            PlaceCropAt(new Vector3(0f, 0.88f, 1f), _matBeetHealed, 0.84f);
        }

        private void PlaceCropAt(Vector3 pos, Material mat, float scale)
        {
            var go = new GameObject("Crop");
            go.transform.SetParent(_cropRoot, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(scale, scale, scale);
            go.AddComponent<MeshFilter>().sharedMesh = _crossCropMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private GameObject CreateAtlasBlock(string name, Transform parent, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _atlasCubeMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private void BuildMaterials()
        {
            _matGrass = LoadBlockAtlasMaterial("Minecraft/atlas_grass");
            _matDirt = LoadBlockAtlasMaterial("Minecraft/atlas_dirt");
            _matCoarseDirt = LoadBlockAtlasMaterial("Minecraft/atlas_coarse_dirt");
            _matDrySoil = LoadBlockAtlasMaterial("Minecraft/atlas_farmland_dry");
            _matWetSoil = LoadBlockAtlasMaterial("Minecraft/atlas_farmland_wet");
            _matWater = LoadBlockAtlasMaterial("Minecraft/atlas_water");
            _matOakPlank = LoadBlockAtlasMaterial("Minecraft/atlas_oak_planks");
            _matOakLog = LoadBlockAtlasMaterial("Minecraft/atlas_oak_log");
            _matCobble = LoadBlockAtlasMaterial("Minecraft/atlas_cobble");
            _matComposter = LoadBlockAtlasMaterial("Minecraft/atlas_composter");
            _matMelonBlock = LoadBlockAtlasMaterial("Minecraft/atlas_melon");

            _matSteveSkin = BuildLitSkinMaterial("Minecraft/skin_steve");
            _matSteveOverlay = BuildBoxCutoutMaterial("Minecraft/skin_steve");
            _matVillagerSkin = BuildLitSkinMaterial("Minecraft/skin_villager_farmer");
            _matVillagerCutout = BuildBoxCutoutMaterial("Minecraft/skin_villager_farmer");
            _matVillagerBrim = BuildCutoutMaterial("Minecraft/skin_villager_farmer");
            _matSlimeSkin = BuildBoxCutoutMaterial("Minecraft/skin_slime");

            _matWheatSick = BuildCutoutMaterial("Minecraft/crop_wheat_sick");
            _matWheatHealed = BuildCutoutMaterial("Minecraft/crop_wheat_healed");
            _matBerrySick = BuildCutoutMaterial("Minecraft/crop_berry_sick");
            _matBerryHealed = BuildCutoutMaterial("Minecraft/crop_berry_healed");
            _matBeetSick = BuildCutoutMaterial("Minecraft/crop_beet_sick");
            _matBeetHealed = BuildCutoutMaterial("Minecraft/crop_beet_healed");
            _matCarrotSick = BuildCutoutMaterial("Minecraft/crop_carrot_sick");
            _matCarrotHealed = BuildCutoutMaterial("Minecraft/crop_carrot_healed");
            _matMelonStemSick = BuildCutoutMaterial("Minecraft/crop_melon_stem_sick");
            _matMelonStemHealed = BuildCutoutMaterial("Minecraft/crop_melon_stem_healed");
            _matDandelion = BuildCutoutMaterial("Minecraft/flower_dandelion");
            _matPoppy = BuildCutoutMaterial("Minecraft/flower_poppy");

            _matParticleGlint = BuildCutoutMaterial("Minecraft/mc_particle_glint");
            _matParticleAngry = BuildCutoutMaterial("Minecraft/mc_particle_angry");
        }

        private Material LoadBlockAtlasMaterial(string resourcePath)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
            }
            return CreateStandardMat(tex);
        }

        private Material BuildLitSkinMaterial(string resourcePath)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
                tex.filterMode = FilterMode.Point;
            return CreateStandardMat(tex);
        }

        private Material BuildBoxCutoutMaterial(string resourcePath)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
                tex.filterMode = FilterMode.Point;

            Material templateMat = Resources.Load<Material>("Minecraft/Shaders/MatRef_UnlitCutout");
            if (templateMat != null)
            {
                var matFromTemplate = new Material(templateMat) { mainTexture = tex };
                _ownedAssets.Add(matFromTemplate);
                return matFromTemplate;
            }

            Shader cutoutShader = Shader.Find("Unlit/Transparent Cutout");
            if (cutoutShader != null)
            {
                var cutoutMat = new Material(cutoutShader) { mainTexture = tex };
                _ownedAssets.Add(cutoutMat);
                return cutoutMat;
            }

            Shader std = Shader.Find("Standard");
            if (std != null)
            {
                var stdMat = new Material(std) { mainTexture = tex };
                if (stdMat.HasProperty("_Mode"))
                    stdMat.SetFloat("_Mode", 1f);
                if (stdMat.HasProperty("_Cutoff"))
                    stdMat.SetFloat("_Cutoff", 0.5f);
                if (stdMat.HasProperty("_Glossiness"))
                    stdMat.SetFloat("_Glossiness", 0f);
                if (stdMat.HasProperty("_Metallic"))
                    stdMat.SetFloat("_Metallic", 0f);
                stdMat.SetOverrideTag("RenderType", "TransparentCutout");
                stdMat.EnableKeyword("_ALPHATEST_ON");
                stdMat.renderQueue = 2450;
                _ownedAssets.Add(stdMat);
                return stdMat;
            }

            return BuildCutoutMaterial(resourcePath);
        }

        private Material BuildCutoutMaterial(string resourcePath)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
                tex.filterMode = FilterMode.Point;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Unlit/Transparent Cutout");
            var mat = new Material(shader) { mainTexture = tex };
            _ownedAssets.Add(mat);
            return mat;
        }

        private Material CreateStandardMat(Texture2D tex)
        {
            Material templateMat = Resources.Load<Material>("Minecraft/Shaders/MatRef_Standard");
            if (templateMat != null)
            {
                var matFromTemplate = new Material(templateMat) { mainTexture = tex };
                _ownedAssets.Add(matFromTemplate);
                return matFromTemplate;
            }

            Shader shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Diffuse");
            if (shader == null)
                shader = Shader.Find("Unlit/Texture");

            var mat = new Material(shader) { mainTexture = tex };
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", 0f);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", 0f);

            _ownedAssets.Add(mat);
            return mat;
        }

        private static Mesh BuildMinecraftBoxMesh(int u, int vTop, int bw, int bh, int bd, int texW, int texH)
        {
            var mesh = new Mesh { name = "McBoxUV" };
            const float h = 0.5f;

            Vector3[] verts =
            {
                // Front (-Z)
                new Vector3(-h, -h, -h), new Vector3(-h,  h, -h), new Vector3( h,  h, -h), new Vector3( h, -h, -h),
                // Back (+Z)
                new Vector3( h, -h,  h), new Vector3( h,  h,  h), new Vector3(-h,  h,  h), new Vector3(-h, -h,  h),
                // Right (-X)
                new Vector3(-h, -h,  h), new Vector3(-h,  h,  h), new Vector3(-h,  h, -h), new Vector3(-h, -h, -h),
                // Left (+X)
                new Vector3( h, -h, -h), new Vector3( h,  h, -h), new Vector3( h,  h,  h), new Vector3( h, -h,  h),
                // Top (+Y)
                new Vector3(-h,  h, -h), new Vector3(-h,  h,  h), new Vector3( h,  h,  h), new Vector3( h,  h, -h),
                // Bottom (-Y)
                new Vector3(-h, -h,  h), new Vector3(-h, -h, -h), new Vector3( h, -h, -h), new Vector3( h, -h,  h),
            };

            Vector2[] RectUv(float x0, float y0, float x1, float y1)
            {
                float uMin = (x0 + 0.05f) / texW;
                float uMax = (x1 - 0.05f) / texW;
                float vMin = 1f - (y1 - 0.05f) / texH;
                float vMax = 1f - (y0 + 0.05f) / texH;
                return new[]
                {
                    new Vector2(uMin, vMin),
                    new Vector2(uMin, vMax),
                    new Vector2(uMax, vMax),
                    new Vector2(uMax, vMin)
                };
            }

            Vector2[] uvFront = RectUv(u + bd, vTop + bd, u + bd + bw, vTop + bd + bh);
            Vector2[] uvBack = RectUv(u + 2 * bd + bw, vTop + bd, u + 2 * bd + 2 * bw, vTop + bd + bh);
            Vector2[] uvRight = RectUv(u, vTop + bd, u + bd, vTop + bd + bh);
            Vector2[] uvLeft = RectUv(u + bd + bw, vTop + bd, u + 2 * bd + bw, vTop + bd + bh);
            Vector2[] uvTop = RectUv(u + bd, vTop, u + bd + bw, vTop + bd);
            Vector2[] uvBot = RectUv(u + bd + bw, vTop, u + bd + 2 * bw, vTop + bd);

            var uvs = new Vector2[24];
            for (int i = 0; i < 4; i++)
            {
                uvs[i] = uvFront[i];
                uvs[4 + i] = uvBack[i];
                uvs[8 + i] = uvRight[i];
                uvs[12 + i] = uvLeft[i];
                uvs[16 + i] = uvTop[i];
                uvs[20 + i] = uvBot[i];
            }

            int[] tris =
            {
                0, 1, 2, 0, 2, 3,
                4, 5, 6, 4, 6, 7,
                8, 9, 10, 8, 10, 11,
                12, 13, 14, 12, 14, 15,
                16, 17, 18, 16, 18, 19,
                20, 21, 22, 20, 22, 23
            };

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh BuildThreeCellCubeMesh()
        {
            var mesh = new Mesh { name = "McBlockAtlasCube" };
            const float h = 0.5f;

            Vector3[] verts =
            {
                new Vector3(-h, -h, -h), new Vector3(-h,  h, -h), new Vector3( h,  h, -h), new Vector3( h, -h, -h),
                new Vector3( h, -h,  h), new Vector3( h,  h,  h), new Vector3(-h,  h,  h), new Vector3(-h, -h,  h),
                new Vector3(-h, -h,  h), new Vector3(-h,  h,  h), new Vector3(-h,  h, -h), new Vector3(-h, -h, -h),
                new Vector3( h, -h, -h), new Vector3( h,  h, -h), new Vector3( h,  h,  h), new Vector3( h, -h,  h),
                new Vector3(-h,  h, -h), new Vector3(-h,  h,  h), new Vector3( h,  h,  h), new Vector3( h,  h, -h),
                new Vector3(-h, -h,  h), new Vector3(-h, -h, -h), new Vector3( h, -h, -h), new Vector3( h, -h,  h),
            };

            const float pad = 0.004f;
            Vector2[] c0 = { new Vector2(0f + pad, pad), new Vector2(0f + pad, 1f - pad), new Vector2(0.3333f - pad, 1f - pad), new Vector2(0.3333f - pad, pad) };
            Vector2[] c1 = { new Vector2(0.3333f + pad, pad), new Vector2(0.3333f + pad, 1f - pad), new Vector2(0.6667f - pad, 1f - pad), new Vector2(0.6667f - pad, pad) };
            Vector2[] c2 = { new Vector2(0.6667f + pad, pad), new Vector2(0.6667f + pad, 1f - pad), new Vector2(1f - pad, 1f - pad), new Vector2(1f - pad, pad) };

            var uvs = new Vector2[24];
            for (int i = 0; i < 4; i++)
            {
                uvs[i] = c1[i];
                uvs[4 + i] = c1[i];
                uvs[8 + i] = c1[i];
                uvs[12 + i] = c1[i];
                uvs[16 + i] = c0[i];
                uvs[20 + i] = c2[i];
            }

            int[] tris =
            {
                0, 1, 2, 0, 2, 3,
                4, 5, 6, 4, 6, 7,
                8, 9, 10, 8, 10, 11,
                12, 13, 14, 12, 14, 15,
                16, 17, 18, 16, 18, 19,
                20, 21, 22, 20, 22, 23
            };

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh BuildHashCropMesh()
        {
            // Minecraft 4-plane '#' hash arrangement (paired with double-sided Cull Off cutout shader)
            var mesh = new Mesh { name = "McCrossCrop" };
            const float o = 0.24f;
            const float h = 0.5f;

            Vector3[] verts =
            {
                new Vector3(-h, -h, -o), new Vector3(-h, h, -o), new Vector3( h, h, -o), new Vector3( h, -h, -o),
                new Vector3(-h, -h,  o), new Vector3(-h, h,  o), new Vector3( h, h,  o), new Vector3( h, -h,  o),
                new Vector3(-o, -h, -h), new Vector3(-o, h, -h), new Vector3(-o, h,  h), new Vector3(-o, -h,  h),
                new Vector3( o, -h, -h), new Vector3( o, h, -h), new Vector3( o, h,  h), new Vector3( o, -h,  h),
            };

            var uvs = new Vector2[16];
            for (int p = 0; p < 4; p++)
            {
                int b = p * 4;
                uvs[b] = new Vector2(0f, 0f);
                uvs[b + 1] = new Vector2(0f, 1f);
                uvs[b + 2] = new Vector2(1f, 1f);
                uvs[b + 3] = new Vector2(1f, 0f);
            }

            int[] tris =
            {
                0, 1, 2, 0, 2, 3,
                4, 5, 6, 4, 6, 7,
                8, 9, 10, 8, 10, 11,
                12, 13, 14, 12, 14, 15
            };

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh BuildQuadMesh()
        {
            return BuildSubQuadMesh(0f, 1f, 0f, 1f);
        }

        private static Mesh BuildSubQuadMesh(float uMin, float uMax, float vMin, float vMax)
        {
            var mesh = new Mesh { name = "McQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(uMin, vMin),
                new Vector2(uMin, vMax),
                new Vector2(uMax, vMax),
                new Vector2(uMax, vMin)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
