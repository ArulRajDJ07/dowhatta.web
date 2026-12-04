// =============================================================
//  HiggsSignaturePad.js
//  Lightweight signature pad (no external dependencies)
//  Safe for Blazor WASM and SSR with dynamic resize support
// =============================================================
window.HiggsSignaturePad = (function () {
    let resizeObserver;

    // Initialize canvas
    function init(canvas) {
        if (!canvas) return;
        const ctx = canvas.getContext("2d");
        ctx.lineWidth = 2;
        ctx.lineCap = "round";
        ctx.strokeStyle = "#000000";
        ctx.clearRect(0, 0, canvas.width, canvas.height);
    }

    // Draw a line segment
    function drawLine(canvas, x1, y1, x2, y2) {
        if (!canvas) return;
        const ctx = canvas.getContext("2d");
        ctx.beginPath();
        ctx.moveTo(x1, y1);
        ctx.lineTo(x2, y2);
        ctx.stroke();
    }

    // Clear the signature pad
    function clear(canvas) {
        if (!canvas) return;
        const ctx = canvas.getContext("2d");
        ctx.clearRect(0, 0, canvas.width, canvas.height);
    }

    // Draw watermark text (centered)
    function drawWatermark(canvas, text) {
        if (!canvas) return;
        const ctx = canvas.getContext("2d");
        const w = canvas.width;
        const h = canvas.height;
        ctx.save();
        ctx.globalAlpha = 0.25;
        ctx.font = "20px sans-serif";
        ctx.fillStyle = "#999";
        ctx.textAlign = "center";
        ctx.textBaseline = "middle";
        ctx.fillText(text || "Signature", w / 2, h / 2);
        ctx.restore();
    }

    // Get signature as Base64 image
    function getDataUrl(canvas) {
        if (!canvas) return "";
        return canvas.toDataURL("image/png");
    }

    // Observe and handle resize
    function observeResize(canvas) {
        if (!canvas) return;

        // Clean up previous observer
        if (resizeObserver) resizeObserver.disconnect();

        resizeObserver = new ResizeObserver(entries => {
            for (let entry of entries) {
                const c = entry.target;
                const ctx = c.getContext("2d");

                // Ensure valid dimensions before resizing
                const newWidth = c.clientWidth;
                const newHeight = c.clientHeight;
                if (!newWidth || !newHeight) return; // prevent 0x0 draw crash

                // Copy existing content
                const temp = document.createElement("canvas");
                temp.width = c.width;
                temp.height = c.height;
                const tempCtx = temp.getContext("2d");
                tempCtx.drawImage(c, 0, 0);

                // Resize and restore content
                c.width = newWidth;
                c.height = newHeight;
                ctx.drawImage(temp, 0, 0);
            }
        });

        resizeObserver.observe(canvas);
    }

    return {
        init,
        drawLine,
        clear,
        drawWatermark,
        getDataUrl,
        observeResize
    };
})();
