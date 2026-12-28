using Higgs.Blazor.Common;
using Higgs.Blazor.Components.Platform.Builder;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Controls
{
    public partial class HiggsDropDown<TValue>
    {
        /// <summary>The page's "a value changed" call, so a pick is seen by the page's field-change steps as a change event would be (a bubbling change event can arrive after the page has re-rendered).</summary>
        [CascadingParameter(Name = HiggsInputUpdate.FieldChangedName)] public EventCallback FieldChanged { get; set; }

        [Parameter] public HiggsField? Field { get; set; }
        [Parameter] public HiggsDropDownType DropDownType { get; set; } = HiggsDropDownType.Default;
        [Parameter] public HiggsFieldType FieldType { get; set; }
        [Parameter] public FormBuilderRenderMode RenderMode { get; set; } = FormBuilderRenderMode.Mobile;

        [Parameter] public TValue? Value { get; set; }
        [Parameter] public EventCallback<TValue?> ValueChanged { get; set; }

        [Parameter] public List<TValue> SelectedValues { get; set; } = new();
        [Parameter] public EventCallback<List<TValue>> SelectedValuesChanged { get; set; }

        [Parameter] public Func<HiggsField, string?, Task<IEnumerable<HiggsDropDownItem>>>? OnLoadOptions { get; set; }

        private List<HiggsDropDownItem> Options { get; set; } = new();
        private string? SearchText { get; set; }
        private bool IsLoading { get; set; }
        private string? ValidationMessage { get; set; }

        protected override async Task OnInitializedAsync()
        {
            Options = ParseOptions();

            // Start from the field's own value (a default from metadata, or a record being edited).
            if (Field?.Value is { Length: > 0 } current && typeof(TValue) == typeof(string))
            {
                if (DropDownType is HiggsDropDownType.MultiSelect or HiggsDropDownType.Tag)
                {
                    if (SelectedValues.Count == 0)
                        SelectedValues = current.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(v => (TValue)(object)v).ToList();
                }
                else if (string.IsNullOrEmpty(Value?.ToString()))
                {
                    Value = (TValue)(object)current;
                }
            }

            switch (DropDownType)
            {
                case HiggsDropDownType.Searchable:
                    await LoadOptionsAsync();
                    break;

                case HiggsDropDownType.MultiSelect:
                case HiggsDropDownType.Default:
                    if ((Options == null || Options.Count == 0) && OnLoadOptions is not null)
                        await LoadOptionsAsync();
                    break;
            }
            DropUnmatchedAddressValue();
        }

        private List<HiggsDropDownItem> ParseOptions()
        {
            if (!string.IsNullOrWhiteSpace(Field?.OptionsJson))
            {
                try
                {
                    return JsonSerializer.Deserialize<List<HiggsDropDownItem>>(Field.OptionsJson!) ?? new();
                }
                catch { }
            }
            return new();
        }

        // A value taken from the page address that isn't one of the choices is dropped, so the list shows "Select…" and a
        // required check stops the save instead of sending an id the user never picked. Values the user chose or a saved
        // record has are left alone.
        private void DropUnmatchedAddressValue()
        {
            if (Field is not { ValueFromAddress: true } || Options is not { Count: > 0 }) return;
            if (DropDownType is HiggsDropDownType.MultiSelect or HiggsDropDownType.Tag) return;
            var current = Value?.ToString();
            if (string.IsNullOrEmpty(current)) return;
            Field.ValueFromAddress = false;
            if (Options.Any(o => string.Equals(o.Value?.ToString(), current, StringComparison.OrdinalIgnoreCase))) return;
            Value = default;
            Field.Value = null;
        }

        private async Task LoadOptionsAsync()
        {
            if (OnLoadOptions is null || Field is null) return;

            IsLoading = true;
            try
            {
                var result = await OnLoadOptions(Field, SearchText);
                if (result != null)
                    Options = result.ToList();
            }
            finally
            {
                IsLoading = false;
                await InvokeAsync(StateHasChanged);
            }
        }

        private async Task OnSearchInput(ChangeEventArgs e)
        {
            SearchText = e.Value?.ToString();
            if (DropDownType == HiggsDropDownType.Searchable)
                await LoadOptionsAsync();
        }

        private async Task OnMultiSelectChanged(ChangeEventArgs e, HiggsDropDownItem item)
        {
            bool isChecked = e.Value?.ToString()?.ToLower() == "true" || e.Value?.ToString()?.ToLower() == "on";
            var converted = (TValue)Convert.ChangeType(item.Value, typeof(TValue))!;

            if (isChecked)
            {
                if (!SelectedValues.Any(v => v?.ToString() == item.Value?.ToString()))
                    SelectedValues.Add(converted);
            }
            else
            {
                SelectedValues.RemoveAll(v => v?.ToString() == item.Value?.ToString());
            }

            await SelectedValuesChanged.InvokeAsync(SelectedValues);

            if (Field != null)
                Field.Value = string.Join(",", SelectedValues.Select(v => v?.ToString()));
            await FieldChanged.InvokeAsync();
        }

        private async Task OnTagSelected(ChangeEventArgs e)
        {
            var val = e.Value?.ToString();
            if (string.IsNullOrEmpty(val)) return;

            var converted = (TValue)Convert.ChangeType(val, typeof(TValue))!;
            SelectedValues.Add(converted);
            await SelectedValuesChanged.InvokeAsync(SelectedValues);

            if (Field != null)
                Field.Value = string.Join(",", SelectedValues.Select(v => v?.ToString()));
        }

        private void RemoveTag(HiggsDropDownItem opt)
        {
            var converted = (TValue)Convert.ChangeType(opt.Value, typeof(TValue))!;
            SelectedValues.RemoveAll(v => v?.ToString() == converted?.ToString());

            if (Field != null)
                Field.Value = string.Join(",", SelectedValues.Select(v => v?.ToString()));
        }

        private async Task EnsureLoaded()
        {
            if (!IsLoading && (Options == null || Options.Count == 0))
                await LoadOptionsAsync();
        }

        private async Task OnValueChanged(ChangeEventArgs e)
        {
            var val = e.Value?.ToString();
            if (val == null) return;

            var converted = (TValue)Convert.ChangeType(val, typeof(TValue))!;
            Value = converted;
            await ValueChanged.InvokeAsync(Value);

            if (Field != null)
                Field.Value = val;
            await FieldChanged.InvokeAsync();
        }
    }
}
