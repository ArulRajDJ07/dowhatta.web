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
    }
}
