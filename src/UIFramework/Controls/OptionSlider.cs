using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// The <c>slider</c> kind: a slider over <c>options</c> (one stop per option, its value is the stop's value)
/// or over a number range (<c>min</c>, <c>max</c>, <c>step</c>). Takes part in saving, resetting, change
/// counting and live reads through its <see cref="FieldTag"/> like a box does.
/// </summary>
public sealed class OptionSlider : Slider
{
    /// <summary>The stops; null for a number range.</summary>
    public List<SettingOption> Options;
    /// <summary>A number range of whole numbers.</summary>
    public bool Whole = true;

    /// <summary>A slider in the theme's look that snaps to its ticks and jumps to where it is clicked.</summary>
    public OptionSlider()
    {
        IsSnapToTickEnabled = true;
        IsMoveToPointEnabled = true;
        Height = 22;
        Template = Ui.SliderTemplate();
    }

    /// <summary>The index of the stop the slider sits on; -1 for a number range.</summary>
    public int Index => Options == null ? -1 : Math.Max(0, Math.Min(Options.Count - 1, (int)Math.Round(Value)));

    private JToken _kept;
    // The kept value the user moved away from, for PutBack.
    private JToken _letGo;
    private bool _puttingBack;

    /// <summary>Whether the slider still holds a kept value no stop offers.</summary>
    public bool IsKept => _kept != null;

    /// <summary>Keeps a stored value the stops do not offer: <see cref="Stored"/> returns it until the slider moves.</summary>
    public void Keep(JToken value)
    {
        _kept = value?.DeepClone();
        // Cleared before the other ValueChanged handlers run: they see the stop that was chosen.
        ValueChanged += (s, e) =>
        {
            if (!_puttingBack)
                Forget();
        };
    }

    private void Forget()
    {
        _letGo = _kept ?? _letGo;
        _kept = null;
    }

    /// <summary>Gives the slider back what <see cref="StoredText"/> said before: a stop, a number, or the kept value no
    /// stop offers, which it keeps again.</summary>
    internal void PutBack(string stored)
    {
        if (_letGo == null || FieldBinding.Invariant(_letGo) != stored)
        {
            Put(stored);
            return;
        }
        _puttingBack = true;
        try
        {
            _kept = _letGo;
            // Where a slider with a kept value stands; the label follows ValueChanged, also where it stands there already.
            if (Value == Minimum)
                OnValueChanged(Value, Value);
            else
                Value = Minimum;
        }
        finally
        {
            _puttingBack = false;
        }
    }

    /// <summary>Lets go of a kept value: the slider's own stop is the value from now on. The value changes without the
    /// slider moving, so its ValueChanged fires here, as in <see cref="Put"/>: the label, the change count, a condition
    /// on the slider and an <c>ask</c> follow.</summary>
    public void LetGo()
    {
        if (_kept == null)
            return;
        Forget();
        OnValueChanged(Value, Value);
    }

    /// <summary>The value as the settings file holds it: the stop's value (a number when it is one), or the number.</summary>
    public JToken Stored
    {
        get
        {
            if (_kept != null)
                return _kept;
            if (Options != null)
            {
                string text = Options.Count == 0 ? "" : Options[Index].Value ?? "";
                return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long whole) ? (JToken)whole : text;
            }
            // A stop of a decimal range is a multiple of the step, with its float noise: three steps of 0.1 are
            // 0.30000000000000004. Ten decimals, as a number box shows, leave 0.3 beside the label and in the file.
            return Whole ? (JToken)(long)Math.Round(Value) : Math.Round(Value, 10);
        }
    }

    /// <summary><see cref="Stored"/> as text, the same on every Windows: a number with a point, never a comma.</summary>
    public string StoredText => FieldBinding.Invariant(Stored);

    /// <summary>Moves the slider to a stored value: a stop's value or index, or a number within the range. A kept
    /// value goes; when the slider already sat on that stop, its ValueChanged still fires, so its label and the
    /// change count follow.</summary>
    public bool Put(JToken value)
    {
        if (!PutValue(value))
            return false;
        if (_kept != null)
        {
            Forget();
            OnValueChanged(Value, Value);
        }
        return true;
    }

    private bool PutValue(JToken value)
    {
        string text = FieldBinding.Invariant(value);
        if (Options != null)
        {
            int at = Options.FindIndex(o => string.Equals(o.Value, text, StringComparison.OrdinalIgnoreCase));
            // A number finds the stop of the same number however either is written: a project's default 2.0 arrives
            // as "2" and is the stop "2.0". It was taken for the index 2 when no stop was a whole number, the stop "5.0".
            if (at < 0 && IsNumber(text, out double wanted))
                at = Options.FindIndex(o => IsNumber(o.Value, out double stop) && stop == wanted);
            if (at < 0 && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int index) && index >= 0 && index < Options.Count
                && !Options.Any(o => IsNumber(o.Value, out _)))
                at = index;
            if (at < 0)
                return false;
            Value = at;
            return true;
        }
        if (!FieldBinding.TryParseFinite(text, out double number))
            return false;
        Value = Math.Max(Minimum, Math.Min(Maximum, number));
        return true;
    }

    /// <summary>A stop's value or a stored one as a number, with a point: "1,000" is none.</summary>
    private static bool IsNumber(string text, out double number) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && !double.IsNaN(number);

    // ---- What a screen reader says ----

    /// <summary>The slider's value as words: the caption of the stop it sits on, or a kept value as it is stored.
    /// Null for a number range, whose number says it.</summary>
    public string ShownText => Options == null ? null : IsKept || Options.Count == 0 ? StoredText : Options[Index].Label ?? Options[Index].Value ?? "";

    private string _said;

    /// <summary>Raises ValueChanged, and tells a screen reader when <see cref="ShownText"/> changes (a slider over
    /// stops).</summary>
    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        string shown = ShownText;
        if (shown == null || shown == _said)
            return;
        string before = _said;
        _said = shown;
        UIElementAutomationPeer.FromElement(this)?.RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, before ?? "", shown);
    }

    /// <summary>A peer that says the caption of a stop, not its index.</summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    /// <summary>A slider over stops says the stop's caption ("Medium"), not its index ("1"): the Value pattern
    /// beside the range, as UI Automation has it for a slider whose values are words.</summary>
    private sealed class Peer : SliderAutomationPeer, IValueProvider
    {
        public Peer(OptionSlider owner) : base(owner)
        {
        }

        private OptionSlider Slider => (OptionSlider)Owner;

        public override object GetPattern(PatternInterface pattern) =>
            pattern == PatternInterface.Value && Slider.Options != null ? this : base.GetPattern(pattern);

        string IValueProvider.Value => Slider.ShownText ?? "";
        bool IValueProvider.IsReadOnly => !Slider.IsEnabled;

        /// <summary>A stop by its caption or its value.</summary>
        void IValueProvider.SetValue(string value)
        {
            if (!IsEnabled())
                throw new ElementNotEnabledException();
            int at = Slider.Options.FindIndex(o => string.Equals(o.Label, value, StringComparison.CurrentCultureIgnoreCase));
            if (at < 0)
                at = Slider.Options.FindIndex(o => string.Equals(o.Value, value, StringComparison.OrdinalIgnoreCase));
            if (at < 0)
                throw new ArgumentException(value);
            if (at == Slider.Index && Slider.IsKept)
                Slider.LetGo();
            else
                Slider.Value = at;
        }
    }
}
