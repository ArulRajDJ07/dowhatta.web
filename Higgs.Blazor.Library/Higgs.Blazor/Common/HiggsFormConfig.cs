using Higgs.Blazor;
using Microsoft.AspNetCore.Components;

using Microsoft.AspNetCore.Components;
using System.Collections.Generic;

namespace HiggsBlazor.Builder
{
    public class HiggsFormConfig<TModel>
    {
        public HiggsFormType FormType { get; set; }

        // --- Behavior Flags ---
        public bool IsMultiStep { get; set; } = false;
        public bool IsReadOnly { get; set; } = false;
        public bool IsAutoSaveEnabled { get; set; } = false;

        // --- Validation Rules ---
        public Dictionary<string, string> ValidationRules { get; set; } = new();

        // --- Metadata or extra configuration ---
        public Dictionary<string, object> Metadata { get; set; } = new();

        // --- Generic Forms ---
        public RenderFragment<TModel>? FormViewTemplate { get; set; }
        public RenderFragment<TModel>? FormViewWithSectionTemplate { get; set; }
        public RenderFragment<TModel>? WizardFormTemplate { get; set; }

        // --- Website Forms ---
        public RenderFragment<TModel>? LandingFormTemplate { get; set; }
        public RenderFragment<TModel>? CheckoutFormTemplate { get; set; }
        public RenderFragment<TModel>? RegistrationFormTemplate { get; set; }
        public RenderFragment<TModel>? FeedbackFormTemplate { get; set; }
        public RenderFragment<TModel>? ContactFormTemplate { get; set; }
        public RenderFragment<TModel>? NewsletterSignupFormTemplate { get; set; }
        public RenderFragment<TModel>? SurveyFormTemplate { get; set; }
        public RenderFragment<TModel>? QuoteRequestFormTemplate { get; set; }

        // --- Business / Admin Forms ---
        public RenderFragment<TModel>? ApprovalFormTemplate { get; set; }
        public RenderFragment<TModel>? AuditFormTemplate { get; set; }
        public RenderFragment<TModel>? DataEntryFormTemplate { get; set; }

        // --- Authentication Forms ---
        public RenderFragment<TModel>? LoginFormTemplate { get; set; }
        public RenderFragment<TModel>? PasswordResetFormTemplate { get; set; }
        public RenderFragment<TModel>? TwoFactorAuthFormTemplate { get; set; }

        // --- Engagement / Marketing Forms ---
        public RenderFragment<TModel>? EventRegistrationFormTemplate { get; set; }
        public RenderFragment<TModel>? DonationFormTemplate { get; set; }
        public RenderFragment<TModel>? FeedbackSurveyFormTemplate { get; set; }

        // --- Active template resolver based on FormType ---
        public RenderFragment<TModel>? FormRenderTemplate => FormType switch
        {
            // Generic
            HiggsFormType.FormView => FormViewTemplate,
            HiggsFormType.FormViewWithSection => FormViewWithSectionTemplate,
            HiggsFormType.WizardForm => WizardFormTemplate,

            // Website
            HiggsFormType.LandingForm => LandingFormTemplate,
            HiggsFormType.CheckoutForm => CheckoutFormTemplate,
            HiggsFormType.RegistrationForm => RegistrationFormTemplate,
            HiggsFormType.FeedbackForm => FeedbackFormTemplate,
            HiggsFormType.ContactForm => ContactFormTemplate,
            HiggsFormType.NewsletterSignupForm => NewsletterSignupFormTemplate,
            HiggsFormType.SurveyForm => SurveyFormTemplate,
            HiggsFormType.QuoteRequestForm => QuoteRequestFormTemplate,

            // Business / Admin
            HiggsFormType.ApprovalForm => ApprovalFormTemplate,
            HiggsFormType.AuditForm => AuditFormTemplate,
            HiggsFormType.DataEntryForm => DataEntryFormTemplate,

            // Authentication
            HiggsFormType.LoginForm => LoginFormTemplate,
            HiggsFormType.PasswordResetForm => PasswordResetFormTemplate,
            HiggsFormType.TwoFactorAuthForm => TwoFactorAuthFormTemplate,

            // Marketing
            HiggsFormType.EventRegistrationForm => EventRegistrationFormTemplate,
            HiggsFormType.DonationForm => DonationFormTemplate,
            HiggsFormType.FeedbackSurveyForm => FeedbackSurveyFormTemplate,

            _ => null
        };

        public HiggsFormConfig<TModel> WithValidationRule(string key, string value)
        {
            ValidationRules[key] = value;
            return this;
        }

        public HiggsFormConfig<TModel> EnableMultiStep(bool enable = true)
        {
            IsMultiStep = enable;
            return this;
        }

        public HiggsFormConfig<TModel> EnableAutoSave(bool enable = true)
        {
            IsAutoSaveEnabled = enable;
            return this;
        }
    }
}
