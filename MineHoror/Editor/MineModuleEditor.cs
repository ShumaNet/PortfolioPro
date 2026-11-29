using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    [CustomEditor(typeof(MineModule))]
    public sealed class MineModuleEditor : UnityEditor.Editor
    {
        private const int CurveSteps = 48;
        private const float PointSize = 0.12f;
        private static readonly string[] s_controlNames = { "_firstControl", "_secondControl", "_thirdControl", "_fourthControl" };

        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            MineModule module = (MineModule)target;

            if (EditorGUI.EndChangeCheck())
                module.RefreshConnectors();

            EditorGUILayout.HelpBox("Edit control points or drag Scene handles, then rebuild geometry. Connectors follow curve endpoints. Keep entrance/exit tangents horizontal and use unit root scale for this catalog.", MessageType.Info);
            EditorGUILayout.LabelField("Rail length", module.Length.ToString("F2") + " m");

            if (GUILayout.Button("Rebuild tunnel, rails and sleepers"))
            {
                Undo.RegisterFullObjectHierarchyUndo(module.gameObject, "Rebuild module geometry");
                PrototypeBuilder.RebuildGeometry(module);
                EditorUtility.SetDirty(module);
            }
        }

        private void OnSceneGUI()
        {
            MineModule module = (MineModule)target;
            serializedObject.Update();

            foreach (string name in s_controlNames)
            {
                SerializedProperty control = serializedObject.FindProperty(name);
                Vector3 position = module.transform.TransformPoint(control.vector3Value);
                EditorGUI.BeginChangeCheck();
                Vector3 updated = Handles.PositionHandle(position, module.transform.rotation);
                Handles.Label(position + Vector3.up * PointSize, control.displayName);

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(module, "Edit rail curve");
                    control.vector3Value = module.transform.InverseTransformPoint(updated);
                    serializedObject.ApplyModifiedProperties();
                    module.RefreshConnectors();
                }
            }

            Handles.color = Color.cyan;
            Vector3 previous = module.EvaluateParameter(0f).position;

            for (int index = 1; index <= CurveSteps; index++)
            {
                Vector3 next = module.EvaluateParameter((float)index / CurveSteps).position;
                Handles.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}
