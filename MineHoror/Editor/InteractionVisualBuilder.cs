using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class InteractionVisualBuilder
    {
        public static Material TextMaterial =>
            EnsureMaterial("World cargo text", "MinePrototype/WorldCargoText");

        public static void ConfigurePlayer(PrototypePlayer player)
        {
            LootOutline outline = player.GetComponent<LootOutline>();

            if (outline == null)
                outline = player.gameObject.AddComponent<LootOutline>();

            outline.Configure(EnsureMaterial("Interaction outline", "MinePrototype/InteractionOutline"));
            InteractionHud hud = player.GetComponent<InteractionHud>();

            if (hud == null)
                hud = player.gameObject.AddComponent<InteractionHud>();

            hud.Configure(player, player.GetComponent<PlayerLoot>());
        }

        private static Material EnsureMaterial(string name, string shaderName)
        {
            string path = "Assets/_Project/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material != null)
                return material;

            Shader shader = Shader.Find(shaderName);

            if (shader == null)
                throw new System.InvalidOperationException("Shader is not imported: " + shaderName);

            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);

            return material;
        }
    }
}
