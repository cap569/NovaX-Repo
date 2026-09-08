using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace NovaX.Helpers
{
    public static class SmoothScrollBehavior
    {
        public static readonly DependencyProperty IsSmoothScrollProperty =
            DependencyProperty.RegisterAttached(
                "IsSmoothScroll",
                typeof(bool),
                typeof(SmoothScrollBehavior),
                new PropertyMetadata(false, OnIsSmoothScrollChanged));

        public static bool GetIsSmoothScroll(DependencyObject obj) => (bool)obj.GetValue(IsSmoothScrollProperty);
        public static void SetIsSmoothScroll(DependencyObject obj, bool value) => obj.SetValue(IsSmoothScrollProperty, value);

        public static readonly DependencyProperty AnimatedVerticalOffsetProperty =
            DependencyProperty.RegisterAttached(
                "AnimatedVerticalOffset",
                typeof(double),
                typeof(SmoothScrollBehavior),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnAnimatedVerticalOffsetChanged));

        public static double GetAnimatedVerticalOffset(DependencyObject obj) => (double)obj.GetValue(AnimatedVerticalOffsetProperty);
        public static void SetAnimatedVerticalOffset(DependencyObject obj, double value) => obj.SetValue(AnimatedVerticalOffsetProperty, value);

        private static readonly ConditionalWeakTable<ScrollViewer, TargetOffsetHolder> _targets = new();

        private class TargetOffsetHolder
        {
            public double TargetOffset = -1;
            public long LastWheelTime = 0;
        }

        private static void OnAnimatedVerticalOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScrollViewer sv)
            {
                sv.ScrollToVerticalOffset((double)e.NewValue);
            }
        }

        private static void OnIsSmoothScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScrollViewer sv)
            {
                if ((bool)e.NewValue)
                {
                    sv.PreviewMouseWheel += Sv_PreviewMouseWheel;
                }
                else
                {
                    sv.PreviewMouseWheel -= Sv_PreviewMouseWheel;
                }
            }
        }

        private static void Sv_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is not ScrollViewer sv) return;

            if (sv.ScrollableHeight <= 0) return;

            e.Handled = true;

            var holder = _targets.GetOrCreateValue(sv);
            double current = sv.VerticalOffset;
            long now = Environment.TickCount64;
            long timeDiff = now - holder.LastWheelTime;
            holder.LastWheelTime = now;

            if (holder.TargetOffset < 0 || Math.Abs(holder.TargetOffset - current) > 600)
            {
                holder.TargetOffset = current;
            }

            // Momentum multiplier for rapid scrolling
            double velocityMultiplier = timeDiff < 110 ? 1.35 : 1.0;
            double step = (e.Delta * 0.95) * velocityMultiplier;
            holder.TargetOffset = Math.Clamp(holder.TargetOffset - step, 0, sv.ScrollableHeight);

            var anim = new DoubleAnimation
            {
                To = holder.TargetOffset,
                Duration = TimeSpan.FromMilliseconds(55),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            sv.BeginAnimation(AnimatedVerticalOffsetProperty, anim, HandoffBehavior.SnapshotAndReplace);
        }
    }
}
