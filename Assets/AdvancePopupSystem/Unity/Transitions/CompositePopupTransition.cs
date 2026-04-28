using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Composition is a prefab-level concern. Drop multiple <see cref="IPopupTransition"/>
    /// MonoBehaviours on the popup prefab (e.g. <see cref="FadePopupTransition"/> +
    /// <see cref="ScalePopupTransition"/>), reference them from this composite, and the view
    /// points at the composite as its <c>Transition</c>.
    /// <para>
    /// Children play in parallel via <see cref="UniTask.WhenAll(UniTask[])"/>.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompositePopupTransition : MonoBehaviour, IPopupTransition
    {
        // Serialized as MonoBehaviour[] because Unity can't serialize interface-typed fields.
        // Each entry must implement IPopupTransition; non-conforming entries are ignored at runtime.
        [SerializeField] private MonoBehaviour[] _children;

        public UniTask PlayInAsync(CancellationToken ct)
            => RunAll(c => c.PlayInAsync(ct));

        public UniTask PlayOutAsync(CancellationToken ct)
            => RunAll(c => c.PlayOutAsync(ct));

        private UniTask RunAll(System.Func<IPopupTransition, UniTask> play)
        {
            if (_children == null || _children.Length == 0) return UniTask.CompletedTask;

            // Allocate exactly the size of valid children to avoid empty entries
            // and to skip non-IPopupTransition MonoBehaviours quietly.
            var valid = _children.OfType<IPopupTransition>().ToArray();
            if (valid.Length == 0) return UniTask.CompletedTask;

            var tasks = new UniTask[valid.Length];
            for (int i = 0; i < valid.Length; i++) tasks[i] = play(valid[i]);
            return UniTask.WhenAll(tasks);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_children == null) return;
            for (int i = 0; i < _children.Length; i++)
            {
                if (_children[i] != null && _children[i] is not IPopupTransition)
                {
                    UnityEngine.Debug.LogWarning(
                        $"[{nameof(CompositePopupTransition)}] Child at index {i} ({_children[i].GetType().Name}) " +
                        $"does not implement IPopupTransition and will be ignored at runtime.",
                        this);
                }
            }
        }
#endif
    }
}
