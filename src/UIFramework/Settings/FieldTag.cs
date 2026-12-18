using System;

namespace UIFramework
{
    /// <summary>How a control's text or state becomes the value that is stored (<see cref="FieldTag.Kind"/>).</summary>
    public enum FieldKind
    {
        /// <summary>A switch: true or false.</summary>
        Bool,
        /// <summary>A whole number an int holds; with a <see cref="FieldTag.Factor"/>, a duration stored in seconds.</summary>
        Int,
        /// <summary>A whole number a long holds.</summary>
        Long,
        /// <summary>A decimal number; a percent is stored as the typed one times its <see cref="FieldTag.Factor"/>.</summary>
        Double,
        /// <summary>Text, trimmed unless <see cref="FieldTag.KeepSpaces"/>; also a dropdown's value and a <c>multi</c>
        /// field's ticked values.</summary>
        String,
        /// <summary>A chat message: stored exactly as typed.</summary>
        Template,
        /// <summary>A list's rows (<see cref="ListEditor"/>).</summary>
        List,
        /// <summary>A time of day, stored as <c>HH:mm</c>.</summary>
        Time
    }

    /// <summary>
    /// What a control's Tag carries: the setting key and how its text becomes a value. Saving, resetting and
    /// change tracking all go through the tag, so a control with a tag is a setting and one without is
    /// furniture. ToString returns the key, for the places that only want the name.
    /// </summary>
    public sealed class FieldTag
    {
        /// <summary>The setting's key: where the control's value is stored.</summary>
        public string Key;
        /// <summary>How the control's text becomes the stored value.</summary>
        public FieldKind Kind = FieldKind.String;

        /// <summary>Typed value times Factor is the stored value: a percent field over a fraction has 0.01.</summary>
        public double Factor = 1.0;
        /// <summary>The lowest number the field stores; a lower one is saved as this. Below 0, a whole-number field
        /// takes a minus.</summary>
        public double Min = double.MinValue;
        /// <summary>The highest number the field stores; a higher one is saved as this.</summary>
        public double Max = double.MaxValue;

        /// <summary>The ceiling settings show "no limit" as 0 and store it as the type's MaxValue.</summary>
        public bool UnlimitedAtZero;

        /// <summary>Never saved and never counted as a change; only a live snapshot carries it.</summary>
        public bool Transient;

        /// <summary>A plain text setting: saved as typed, spaces at either end included (a separator " | ", a prefix
        /// "🎲 "). Without it a text is trimmed, as names, paths, colours and tokens want.</summary>
        public bool KeepSpaces;

        /// <summary>A <c>multi</c> field: the values of its choices, in their order. The box then holds the ticked ones
        /// as comma-separated text (see <see cref="FieldBinding.MultiValues"/>). Null on any other field.</summary>
        public string[] Choices;

        /// <summary>A <c>time</c> field whose default is empty: it may be left empty. Any other must hold a time.</summary>
        public bool AllowEmpty;

        /// <summary>A dropdown whose options come from the project (<c>optionsFrom</c>): what it offers is what the
        /// project names right now, not all it may hold. A value from outside none of its options has (an import) is
        /// taken as text; the dropdown then keeps it as an entry of its own, as it keeps the stored value.</summary>
        public bool OptionsAsked;

        /// <summary>A tag for the setting of this key, read as this kind.</summary>
        public FieldTag(string key, FieldKind kind) { Key = key; Kind = kind; }

        /// <summary>The key.</summary>
        public override string ToString() => Key;

        /// <summary>A control's Tag as a field tag, or null when it is none.</summary>
        public static FieldTag Of(object tag) => tag as FieldTag;
    }
}
