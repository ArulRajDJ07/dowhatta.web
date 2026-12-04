using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor
{
    public enum Product
    {
        Joshbrains,
        theappstars,
        appstudio,
        paperdoc,
        theconnectapi,
        Konnect
    }

    public enum HiggsBannerType
    {
        SimpleBanner,
        Banner,
        TextOnly,
        TileCard,
        BannerWithAction
    }

   
    public enum HiggsQuestionType
    {
        Radio,          // Traditional Yes/No radio
        Checkbox,       // Single checkbox (confirmation style)
        ButtonChoice    // Yes/No as button style (visual buttons)
    }
    public enum HiggsAccordionType
    {
        Collapsible,
        ListView,
        ListWithAction
    }

    public enum HiggsFormBuilderType
    {
        Collection,
        Form
    }

    public enum HiggsTabStyle
    {
        Default = 0,        // "tabs-default"
        Rounded = 1 << 0,   // "tabs-rounded"
        Small = 1 << 1,     // "tabs-small"
        Large = 1 << 2,     // "tabs-large"
        NoBorder = 1 << 3   // "tabs-no-border"
    }
    

    public enum AppView
    {
        GetStarted,
        Registration,
        Login,
        Verifiy,
        SetLocation,
        CategoryListing,
        ProductListing,
        OrderConformation,
        OrderListing,
        ManageMenu,
        ManageUser,
        Managepage,
        ManageSales,
        AddNewUser,
        AddNewDish,
        AddNewMenu,
        AdminAcccount,
        ExpressBilling,
        Inventory,
        AddNewInventory,
        InventoryFormula,
        AddNewInventoryFormula,
        CheckOut,
        Invoice,
        Tracking
    }

    public enum IdentityStage
    {
        GetStarted,
        RoleSelection,
        Register,
        Password,
        Login,
        Verify,
        Location,
        SetPassword,
        FieldPartnerRegistration,
        MobileEntry,
        OTPVerification,
        VehicleSelection,
        CitySelection,
        DocumentUpload,
        RegistrationComplete
    }

    public enum PartnerRole
    {
        None,
        FieldPartner,
        ApartmentPartner,
        BrandPartner
    }



    public enum IdentityAuthMethod
    {
        Basic,
        TwoFactor
    }


    public enum AppTheme
    {
        Light,
        Dark,
    }

    public enum HiggsToggleStyle
    {
        Highlight,   // Card-style iOS switch (current)
        Inline       // Aligned with other input controls
    }

    public enum HiggsDropDownType
    {
        Default = 0,
        Searchable = 1,
        MultiSelect = 2,
        Tag = 3
    }
    public enum HiggsFileUploadType
    {
        FileUpload = 0,   // Standard "Choose File" button
        DropFileArea = 1  // Drag & Drop zone with preview
    }

    public enum HiggsSignaturePadStyle
    {
        Inline = 1,
        Highlight = 2
    }
    public enum HiggsInputStyle
    {
        Modern,      // "input-style has-borders ..."
        Minimalist   // "input-style no-borders ..."
    }
    public enum HiggsFieldType
    {
        // ==============================
        // 1 - 19 : Basic Input Controls
        // ==============================
        TextBox = 1,
        Label = 2,
        TextArea = 3,
        Password = 4,
        Email = 5,
        Number = 6,
        Date = 7,
        Time = 8,
        DateTime = 9,
        Month = 10,
        Week = 11,
        Url = 12,
        Telephone = 13,
        Search = 14,
        Color = 15,
        MaskedInput = 16,
        HtmlEditor = 17,
        ToggleSwitch = 19,

        // ==============================
        // 20 - 29 : Choice Controls
        // ==============================
        DropDown = 20,
        MultiSelect = 21,
        RadioButton = 22,
        CheckBoxSingleSelect = 23,
        CheckBoxMultiSelect = 24,
        AutoComplete = 26,
        TagInput = 27,
        ChipList = 28,

        // ==============================
        // 30 - 39 : File and Media Inputs
        // ==============================
        FileUpload = 30,
        ImageUpload = 31,
        VideoUpload = 32,
        AudioUpload = 33,
        Image = 34,
        FilePreview = 35,
        DropFileArea = 36,

        // ==============================
        // 40 - 49 : Special Data / Numeric Controls
        // ==============================
        Boolean = 40,
        Currency = 41,
        Percentage = 42,
        Rating = 43,
        Slider = 44,
        Range = 45,
        Stepper = 46,
        ProgressBar = 47,
        Spinner = 48,

        // ==============================
        // 50 - 59 : Layout / Structural
        // ==============================
        Accordion = 52,
        Calendar = 57,
        Card = 54,
        Container = 55,
        Divider = 50,
        Repeater = 56,
        SectionHeader = 51,
        TabControl = 53,
        Timeline = 58,

        // ==============================
        // 60 - 69 : Interactive / Composite Controls
        // ==============================
        Button = 60,
        Captcha = 65,
        CodeEditor = 67,
        IconButton = 61,
        Link = 62,
        Map = 63,
        QRCode = 64,
        SignaturePad = 66,

        // ==============================
        // 100+ : Domain-Specific Field Types
        // ==============================
        Address = 110,
        Aliases = 104,
        ApplicantSignature = 107,
        BirthDate = 109,
        Country = 111,
        EmailAddress = 102,
        Gender = 114,
        Height = 103,
        MaritalStatus = 115,
        PhoneNumber = 101,
        PreferredContactMethod = 106,
        Question = 105,
        SignerSignature = 108,
        SSN = 100,
        State = 112,
        ZipCode = 113,

        // ==============================
        // 200+ : Application-Specific / Business Fields
        // ==============================
        Cuisine = 201,
        Dish = 205,
        Inventory = 206,
        MealType = 200,
        Menu = 204,
        Price = 202,
        UserRole = 203
    }



    public enum HiggsMainPageType
    {
        Default,
        Custom
    }
}
