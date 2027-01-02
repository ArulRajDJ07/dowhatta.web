// Google's "Sign in with Google" button. Served as: _content/theappstars.Higgs/js/higgs-google.js
// Loads Google's script on demand, draws the button, and hands the ID token (credential) back to Blazor. Nothing is stored here.

let loading;
function loadGoogle() {
    if (window.google && window.google.accounts && window.google.accounts.id) return Promise.resolve();
    if (!loading) loading = new Promise((resolve, reject) => {
        const s = document.createElement("script");
        s.src = "https://accounts.google.com/gsi/client";
        s.async = true;
        s.onload = () => resolve();
        s.onerror = () => { loading = null; reject(new Error("Google could not be loaded.")); };
        document.head.appendChild(s);
    });
    return loading;
}

export async function render(element, clientId, dotNetRef, width) {
    try {
        await loadGoogle();
        window.google.accounts.id.initialize({
            client_id: clientId,
            callback: r => dotNetRef.invokeMethodAsync("OnCredential", r.credential),
            ux_mode: "popup",
            auto_select: false
        });
        window.google.accounts.id.renderButton(element, { type: "standard", theme: "outline", size: "large", text: "continue_with", shape: "pill", width: width || 280 });
        return true;
    } catch (e) {
        return false;
    }
}
