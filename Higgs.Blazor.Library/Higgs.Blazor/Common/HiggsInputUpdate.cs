namespace Higgs.Blazor.Common
{
    /// <summary>
    /// How text inputs send what the user types. A page that cascades true under <see cref="OnChangeName"/> gets
    /// the value when the user leaves the field (the change event) instead of on every keystroke (input). On Blazor
    /// Server every event is a round trip, so this keeps typing smooth on a phone with a weak signal.
    /// </summary>
    public static class HiggsInputUpdate
    {
        public const string OnChangeName = "HiggsUpdateOnChange";

        /// <summary>
        /// A page cascades an EventCallback under this name for controls whose value changes without a change event
        /// (e.g. the counter's buttons): calling it lets the page check its fields and rules again, as a change event would.
        /// </summary>
        public const string FieldChangedName = "HiggsFieldChanged";
    }
}
