using System;
using System.Drawing;

namespace VALHUB
{
    public class CrosshairSettings
    {
        // Basic Properties
        public float Size { get; set; } = 4.0f;
        public float Thickness { get; set; } = 2.0f;
        public float Gap { get; set; } = 3.0f;
        public float OutlineThickness { get; set; } = 1.0f;
        
        // Colors
        public Color CrosshairColor { get; set; } = Color.FromArgb(0, 255, 127);
        public Color OutlineColor { get; set; } = Color.Black;
        public float Alpha { get; set; } = 1.0f;
        
        // Style Options
        public bool ShowOutline { get; set; } = true;
        public bool ShowDot { get; set; } = false;
        public bool ShowTop { get; set; } = true;
        public bool ShowBottom { get; set; } = true;
        public bool ShowLeft { get; set; } = true;
        public bool ShowRight { get; set; } = true;
        
        // Advanced
        public float DotSize { get; set; } = 2.0f;
        public float InnerLines { get; set; } = 0.0f;
        public float MovementError { get; set; } = 0.0f;
        public float FiringError { get; set; } = 0.0f;
        
        // Animation
        public bool EnableAnimation { get; set; } = false;
        public float AnimationSpeed { get; set; } = 1.0f;
        
        public CrosshairSettings Clone()
        {
            return new CrosshairSettings
            {
                Size = this.Size,
                Thickness = this.Thickness,
                Gap = this.Gap,
                OutlineThickness = this.OutlineThickness,
                CrosshairColor = this.CrosshairColor,
                OutlineColor = this.OutlineColor,
                Alpha = this.Alpha,
                ShowOutline = this.ShowOutline,
                ShowDot = this.ShowDot,
                ShowTop = this.ShowTop,
                ShowBottom = this.ShowBottom,
                ShowLeft = this.ShowLeft,
                ShowRight = this.ShowRight,
                DotSize = this.DotSize,
                InnerLines = this.InnerLines,
                MovementError = this.MovementError,
                FiringError = this.FiringError,
                EnableAnimation = this.EnableAnimation,
                AnimationSpeed = this.AnimationSpeed
            };
        }
    }
}
