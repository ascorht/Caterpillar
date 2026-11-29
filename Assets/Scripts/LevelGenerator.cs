using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CaterpillarPrototype
{
    public sealed class LevelGenerator : MonoBehaviour
    {
        public const int PlatformLayer = 8;
        public const int HazardLayer = 9;
        public const int LevelCount = 42;
        public const float LevelSpacing = 6f;
        public float GroundY => -(LevelCount + 1) * LevelSpacing;
        private Material branchMaterial, hazardMaterial;

        public void GenerateLevel()
        {
            branchMaterial = MakeMaterial(new Color(0.44f, 0.23f, 0.1f));
            hazardMaterial = MakeMaterial(new Color(0.9f, 0.22f, 0.15f));
            var trunk = CreateCube("Tree background", new Vector3(0, GroundY / 2f, 4), new Vector3(25, -GroundY + 20, 1), new Color(0.30f, 0.19f, 0.12f));
            trunk.transform.SetParent(transform);
            CreateBranch("Start branch", 0, 0, 22, 0.8f);
            // Alternating safe lanes, with several short ledges and gaps for silk or jumping.
            for (int i = 1; i <= LevelCount; i++)
            {
                float y = -i * LevelSpacing;
                float shift = (i % 4 - 1.5f) * 1.1f;
                if (i % 3 == 0)
                {
                    CreateBranch("Branch left " + i, -6.5f + shift, y, 7f, 0.65f);
                    CreateBranch("Branch right " + i, 5.5f + shift, y, 8f, 0.65f);
                }
                else
                {
                    float x = i % 2 == 0 ? -3.5f : 3.5f;
                    CreateBranch("Branch " + i, x, y, i % 5 == 0 ? 10f : 12f, 0.65f);
                    CreateBranch("Ledge " + i, -x * 2.4f, y + 1.5f, 3f, 0.5f);
                }
                if (i > 2 && i % 3 == 1) CreateHazard(i % 2 == 0 ? -3.5f : 3.5f, y + 0.85f, i);
            }
            CreateBranch("Ground", 0, GroundY, 34, 1f);
        }

        private void CreateBranch(string name, float x, float y, float width, float height)
        {
            var obj = CreateCube(name, new Vector3(x, y, 0), new Vector3(width, height, 1.5f), Color.white, branchMaterial);
            obj.layer = PlatformLayer; obj.AddComponent<BoxCollider2D>(); obj.transform.SetParent(transform);
        }
        private void CreateHazard(float x, float y, int index)
        {
            var obj = CreateCube("Thorn " + index, new Vector3(x, y, 0), new Vector3(1.3f, 1.1f, 1f), Color.white, hazardMaterial);
            obj.layer = HazardLayer;
            var collider = obj.AddComponent<BoxCollider2D>();
            if (collider == null) { Debug.LogError($"Failed to add BoxCollider2D to {obj.name}.", obj); Destroy(obj); return; }
            collider.isTrigger = true;
            obj.AddComponent<Hazard>(); obj.transform.SetParent(transform);
        }
        public static Material MakeMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader); material.color = color; return material;
        }
        public static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Color color, Material material = null)
        {
            // The physics root must never contain the primitive's 3D BoxCollider: Destroy is deferred.
            var obj = new GameObject(name);
            obj.transform.position = position; obj.transform.localScale = scale;
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Visual"; visual.transform.SetParent(obj.transform, false);
            Destroy(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = material != null ? material : MakeMaterial(color);
            return obj;
        }
    }
}

