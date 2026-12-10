using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Components
{
    public class RangeSlider : VisualElement
    {
        private readonly VisualElement _rail = new VisualElement();
        private readonly VisualElement _fill = new VisualElement();
        private readonly VisualElement _knob = new VisualElement();
        private float _value;
        private bool _dragging;

        public RangeSlider()
        {
            AddToClassList("elora-slider");
            _rail.AddToClassList("elora-slider__rail");
            _rail.pickingMode = PickingMode.Ignore;
            VisualElement track = new VisualElement { pickingMode = PickingMode.Ignore };
            track.AddToClassList("elora-slider__track");
            _fill.AddToClassList("elora-slider__fill");
            _fill.pickingMode = PickingMode.Ignore;
            _knob.AddToClassList("elora-slider__knob");
            _knob.pickingMode = PickingMode.Ignore;
            _rail.Add(track);
            _rail.Add(_fill);
            _rail.Add(_knob);
            Add(_rail);
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            Refresh();
        }

        public event Action<float> ValueChanged;

        public float Value
        {
            get => _value;
            set
            {
                _value = Mathf.Clamp01(value);
                Refresh();
            }
        }

        private void OnPointerDown(PointerDownEvent pointerEvent)
        {
            if (pointerEvent.button != 0)
            {
                return;
            }

            _dragging = true;
            this.CapturePointer(pointerEvent.pointerId);
            Move(pointerEvent.position);
            pointerEvent.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent pointerEvent)
        {
            if (_dragging)
            {
                Move(pointerEvent.position);
            }
        }

        private void OnPointerUp(PointerUpEvent pointerEvent)
        {
            if (_dragging == false)
            {
                return;
            }

            _dragging = false;
            this.ReleasePointer(pointerEvent.pointerId);
        }

        private void Move(Vector2 position)
        {
            float width = _rail.layout.width;

            if (width <= 0f)
            {
                return;
            }

            float value = Mathf.Clamp01(_rail.WorldToLocal(position).x / width);

            if (Mathf.Approximately(value, _value))
            {
                return;
            }

            _value = value;
            Refresh();
            ValueChanged?.Invoke(_value);
        }

        private void Refresh()
        {
            _fill.style.width = Length.Percent(_value * 100f);
            _knob.style.left = Length.Percent(_value * 100f);
        }
    }
}
