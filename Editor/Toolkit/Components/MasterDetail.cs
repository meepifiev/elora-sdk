using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Components
{
    public class MasterDetail : VisualElement
    {
        private const string ClassName = "elora-master-detail";
        private const string ItemClass = "elora-master-detail__item";
        private const string SelectedClass = "elora-master-detail__item--selected";
        private const string ContentClass = "elora-master-detail__content";

        private readonly List<string> _keys = new List<string>();
        private readonly List<Func<VisualElement>> _builders = new List<Func<VisualElement>>();
        private readonly VisualElement _list = new VisualElement();
        private readonly VisualElement _detail = new VisualElement();
        private readonly string _stateKey;
        private readonly Action _changed;

        public MasterDetail(string stateKey, Action changed)
        {
            _stateKey = stateKey ?? throw new ArgumentNullException(nameof(stateKey));
            _changed = changed ?? throw new ArgumentNullException(nameof(changed));
            AddToClassList(ClassName);
            _list.AddToClassList("elora-master-detail__list");
            _detail.AddToClassList("elora-master-detail__detail");
            hierarchy.Add(_list);
            hierarchy.Add(_detail);
        }

        public void Add(string textKey, Func<VisualElement> build)
        {
            _keys.Add(textKey);
            _builders.Add(build);
        }

        public void Build()
        {
            int selected = Math.Max(0, _keys.IndexOf(SessionState.GetString(_stateKey, string.Empty)));

            for (int index = 0; index < _keys.Count; index++)
            {
                string key = _keys[index];
                LocalizedLabel item = new LocalizedLabel(key);
                item.AddToClassList(ItemClass);
                item.EnableInClassList(SelectedClass, index == selected);
                item.AddManipulator(new Clickable(() => Select(key)));
                _list.Add(item);
            }

            if (_keys.Count == 0)
            {
                return;
            }

            VisualElement content = _builders[selected]();
            content.AddToClassList(ContentClass);
            _detail.Add(content);
        }

        private void Select(string key)
        {
            SessionState.SetString(_stateKey, key);
            _changed();
        }
    }
}
