using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Popups;
using Popups.Unity;
using UnityEditor;
using UnityEngine;

namespace Popups.Editor
{
    [CustomPropertyDrawer(typeof(ControllerTypePickerAttribute))]
    public sealed class ControllerTypePickerDrawer : PropertyDrawer
    {
        private static Type[] _types;
        private static GUIContent[] _labels;
        private static string[] _qualifiedNames;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.LabelField(position, label.text, "ControllerTypePicker only supports string fields");
                return;
            }

            EnsureCache();

            using (new EditorGUI.PropertyScope(position, label, property))
            {
                var current = property.stringValue;
                var currentIndex = IndexOfQualifiedName(current);
                var displayedIndex = currentIndex < 0 ? 0 : currentIndex + 1;   // slot 0 = "(none / unresolved)"

                var labels = BuildLabelsWithFallback(current, currentIndex);
                var newDisplayed = EditorGUI.Popup(position, label, displayedIndex, labels);

                if (newDisplayed != displayedIndex)
                {
                    property.stringValue = newDisplayed == 0
                        ? string.Empty
                        : _qualifiedNames[newDisplayed - 1];
                }
            }
        }

        private static GUIContent[] BuildLabelsWithFallback(string current, int currentIndex)
        {
            // Slot 0 is a placeholder. If the saved value doesn't match any discovered type
            // we still want to surface it (so users can see the broken reference and fix it).
            if (currentIndex >= 0 || string.IsNullOrEmpty(current))
            {
                var withNone = new GUIContent[_labels.Length + 1];
                withNone[0] = new GUIContent("(none)");
                Array.Copy(_labels, 0, withNone, 1, _labels.Length);
                return withNone;
            }

            var withMissing = new GUIContent[_labels.Length + 1];
            withMissing[0] = new GUIContent($"(missing) {ShortName(current)}");
            Array.Copy(_labels, 0, withMissing, 1, _labels.Length);
            return withMissing;
        }

        private static int IndexOfQualifiedName(string name)
        {
            if (string.IsNullOrEmpty(name)) return -1;
            for (int i = 0; i < _qualifiedNames.Length; i++)
                if (_qualifiedNames[i] == name) return i;
            return -1;
        }

        private static void EnsureCache()
        {
            if (_types != null) return;

            var found = new List<Type>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] asmTypes;
                try { asmTypes = asm.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { asmTypes = ex.Types.Where(t => t != null).ToArray(); }
                catch { continue; }

                foreach (var t in asmTypes)
                {
                    if (t == null || t.IsAbstract || t.IsInterface || t.IsGenericTypeDefinition) continue;
                    if (!typeof(IPopupController).IsAssignableFrom(t)) continue;
                    found.Add(t);
                }
            }

            _types = found.OrderBy(t => t.FullName, StringComparer.Ordinal).ToArray();
            _qualifiedNames = _types.Select(t => t.AssemblyQualifiedName).ToArray();
            _labels = _types.Select(BuildLabel).ToArray();
        }

        private static GUIContent BuildLabel(Type t)
        {
            // Slash-separate namespace so Unity's Popup field renders nested submenus.
            var ns = t.Namespace ?? "(global)";
            return new GUIContent($"{ns.Replace('.', '/')}/{t.Name}");
        }

        private static string ShortName(string assemblyQualified)
        {
            if (string.IsNullOrEmpty(assemblyQualified)) return "(empty)";
            var comma = assemblyQualified.IndexOf(',');
            return comma > 0 ? assemblyQualified.Substring(0, comma) : assemblyQualified;
        }

        [InitializeOnLoadMethod]
        private static void HookDomainReload()
        {
            // Discovered types are stale after a recompile. Rebuild on next paint.
            AssemblyReloadEvents.afterAssemblyReload += () =>
            {
                _types = null;
                _qualifiedNames = null;
                _labels = null;
            };
        }
    }
}
