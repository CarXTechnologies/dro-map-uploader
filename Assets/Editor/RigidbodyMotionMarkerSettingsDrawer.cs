using CarX.Modding.Creator.Runtime;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    [CustomPropertyDrawer(typeof(RigidbodyMotionMarkerSettings))]
    public sealed class RigidbodyMotionMarkerSettingsDrawer : PropertyDrawer
    {
        private static float Line => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => 5 * Line;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            void Field(string name, string title, string tooltip)
            {
                EditorGUI.PropertyField(line, property.FindPropertyRelative(name), new GUIContent(title, tooltip));
                line.y += Line;
            }

            Field("clip", "Clip", "Animates the position and rotation of this object. Curves of children, scale and other components are ignored.");
            Field("samplesPerSecond", "Bake samples per second", "How often the clip is sampled, in clip time.");
            Field("speed", "Playback speed", "A cycle lasts the clip length divided by the speed.");
            Field("phase", "Start phase (0..1)", "Offset of the cycle, as a fraction of the clip length.");
            EditorGUI.LabelField(line, " ", Summary(property));
            EditorGUI.EndProperty();
        }

        private static string Summary(SerializedProperty property)
        {
            var clip = property.FindPropertyRelative("clip").objectReferenceValue as AnimationClip;
            var speed = property.FindPropertyRelative("speed").floatValue;
            var body = (property.serializedObject.targetObject as Component)?.GetComponent<Rigidbody>();
            if (body == null) return "Add a Rigidbody to this object.";
            if (clip == null) return "Assign a clip.";
            var kind = body.isKinematic ? "kinematic: cars can drive on it" : "dynamic: wheels don't drive on it";
            return speed > 0 ? $"Cycle {clip.length / speed:0.##} s, {kind}" : kind;
        }
    }
}
