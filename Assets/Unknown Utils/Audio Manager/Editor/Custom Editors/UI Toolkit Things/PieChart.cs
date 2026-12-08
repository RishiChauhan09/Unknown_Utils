using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unknown.Manager.AudioManager
{
    public class PieChart : VisualElement {
        public struct Slice {
            public string label;
            public float value;
            public Color color;
        }

        private List<Slice> _slices = new List<Slice>();

        public PieChart() {
            style.flexGrow = 1;
            generateVisualContent += OnGenerateVisualContent;
        }

        public void SetData(List<Slice> slices) {
            _slices = slices;
            MarkDirtyRepaint(); // triggers a redraw
        }

        private void OnGenerateVisualContent(MeshGenerationContext ctx) {
            float total = 0f;
            foreach(var s in _slices) total += Mathf.Max(0, s.value);
            if(total <= 0f) return;

            Rect r = contentRect;
            Vector2 center = r.center;
            float radius = Mathf.Min(r.width, r.height) * 0.5f;
            if(radius <= 0f) return;

            var painter = ctx.painter2D;
            float startAngle = -90f; // start at 12 o'clock

            foreach(var s in _slices) {
                if(s.value <= 0f) continue;

                float sweep = s.value / total * 360f;
                float endAngle = startAngle + sweep;

                painter.fillColor = s.color;
                painter.BeginPath();
                painter.MoveTo(center);
                painter.Arc(center, radius, startAngle, endAngle);
                painter.ClosePath();
                painter.Fill();

                startAngle = endAngle;
            }
        }
    }
}
