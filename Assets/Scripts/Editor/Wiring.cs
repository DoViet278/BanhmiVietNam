using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BanhMi.EditorTools
{
    /// <summary>Assigns private [SerializeField] values, failing loudly if a field was renamed.</summary>
    public static class Wiring
    {
        public static void Set(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = Find(serialized, target, field);
            switch (value)
            {
                case int number: property.intValue = number; break;
                case bool flag: property.boolValue = flag; break;
                case float number: property.floatValue = number; break;
                case string text: property.stringValue = text; break;
                case Vector2 vector: property.vector2Value = vector; break;
                case Object reference when reference != null: property.objectReferenceValue = reference; break;
                default: throw new ArgumentException($"Missing or unsupported value for {target.name}.{field}");
            }
            if (value is Object && property.objectReferenceValue == null)
            {
                throw new ArgumentException($"Wrong reference type for {target.name}.{field}");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Set(Object target, params (string field, object value)[] values)
        {
            foreach ((string field, object value) in values) Set(target, field, value);
        }

        public static void SetList(Object target, string field, IEnumerable<Object> values)
        {
            Object[] items = values.ToArray();
            var serialized = new SerializedObject(target);
            SerializedProperty list = Find(serialized, target, field);
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Find(SerializedObject serialized, Object target, string field)
        {
            return serialized.FindProperty(field)
                ?? throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
        }
    }
}
