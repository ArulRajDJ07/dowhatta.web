



var HiggsTheme = HiggsTheme || {};
HiggsTheme.SetClass = function (theme) {
    document.body.classList.add(theme);
};

HiggsTheme.RemoveClass = function (theme) {
    document.body.classList.remove(theme);
};

// Helper function to download file from base64 data
window.downloadFile = function (filename, base64Data, contentType) {
    try {
        // Decode base64 to binary
        const binaryString = window.atob(base64Data);
        const bytes = new Uint8Array(binaryString.length);
        for (let i = 0; i < binaryString.length; i++) {
            bytes[i] = binaryString.charCodeAt(i);
        }
        
        // Create blob
        const blob = new Blob([bytes], { type: contentType || 'application/octet-stream' });
        
        // Create download link
        const link = document.createElement('a');
        link.href = window.URL.createObjectURL(blob);
        link.download = filename;
        
        // Trigger download
        document.body.appendChild(link);
        link.click();
        
        // Cleanup
        document.body.removeChild(link);
        window.URL.revokeObjectURL(link.href);
    } catch (error) {
        console.error('Error downloading file:', error);
    }
};
