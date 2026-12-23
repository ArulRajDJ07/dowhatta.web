using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

namespace Higgs.Blazor.Components.Platform.Dynamic
{
    /// <summary>
    /// Keeps one failing section from taking the whole page down. When something inside throws while drawing,
    /// the section shows a short message with a reference the user can quote to support, and a Try again button;
    /// the rest of the page keeps working. The error is logged once, with that reference, the section and the
    /// current trace id, so support can find it in the logs or Application Insights.
    /// </summary>
    public class HiggsSectionErrorBoundary : ErrorBoundaryBase
    {
        [Inject] private ILogger<HiggsSectionErrorBoundary> Logger { get; set; } = default!;

        /// <summary>The section's title, for the log and the message.</summary>
        [Parameter] public string? SectionTitle { get; set; }

        /// <summary>What the user reads in place of the section.</summary>
        [Parameter] public string Message { get; set; } = "This part of the page couldn't be shown.";

        /// <summary>The reference shown for the current error, or null while the section is fine.</summary>
        public string? Reference { get; private set; }

        protected override Task OnErrorAsync(Exception exception)
        {
            Reference = HiggsErrorReference.New();
            Logger.LogError(exception,
                "Section {SectionTitle} failed to render. Reference {ErrorReference}, trace {TraceId}.",
                string.IsNullOrWhiteSpace(SectionTitle) ? "(untitled)" : SectionTitle,
                Reference,
                System.Diagnostics.Activity.Current?.TraceId.ToString());
            return Task.CompletedTask;
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            if (CurrentException is null)
            {
                builder.AddContent(0, ChildContent);
                return;
            }

            builder.OpenElement(1, "div");
            builder.AddAttribute(2, "class", "card card-style higgs-section-error");
            builder.OpenElement(3, "div");
            builder.AddAttribute(4, "class", "content text-center");
            builder.AddAttribute(5, "role", "alert");

            if (!string.IsNullOrWhiteSpace(SectionTitle))
            {
                builder.OpenElement(6, "h2");
                builder.AddAttribute(7, "class", "font-16 font-700 mb-2");
                builder.AddContent(8, SectionTitle);
                builder.CloseElement();
            }

            builder.OpenElement(9, "p");
            builder.AddAttribute(10, "class", "mb-1");
            builder.AddContent(11, Message);
            builder.CloseElement();

            builder.OpenElement(12, "p");
            builder.AddAttribute(13, "class", "font-11 opacity-60 mb-3");
            builder.AddContent(14, $"Reference: {Reference}");
            builder.CloseElement();

            builder.OpenElement(15, "button");
            builder.AddAttribute(16, "type", "button");
            builder.AddAttribute(17, "class", "btn btn-xs rounded-s border-highlight color-highlight font-600");
            builder.AddAttribute(18, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, TryAgain));
            builder.AddContent(19, "Try again");
            builder.CloseElement();

            builder.CloseElement();
            builder.CloseElement();
        }

        private void TryAgain()
        {
            Reference = null;
            Recover();
        }
    }

    /// <summary>Short references for errors shown to users: eight letters and digits, easy to read out.</summary>
    public static class HiggsErrorReference
    {
        // No 0/O or 1/I/L, so a reference read over the phone comes back right.
        private const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

        public static string New()
        {
            Span<char> chars = stackalloc char[8];
            for (var i = 0; i < chars.Length; i++)
                chars[i] = Alphabet[System.Security.Cryptography.RandomNumberGenerator.GetInt32(Alphabet.Length)];
            return new string(chars);
        }
    }
}
