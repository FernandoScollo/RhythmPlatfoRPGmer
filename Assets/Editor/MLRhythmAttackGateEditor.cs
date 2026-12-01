using UnityEditor;

[CustomEditor(typeof(MLRhythmAttackGate))]
[CanEditMultipleObjects]
public class MLRhythmAttackGateEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        foreach (var selected in targets)
            if (!((MLRhythmAttackGate)selected).HasSelectedChannels)
            {
                EditorGUILayout.HelpBox("Sin canales A/B seleccionados: el enemigo patrulla y persigue, pero no inicia ataques.", MessageType.Warning);
                break;
            }
    }
}
