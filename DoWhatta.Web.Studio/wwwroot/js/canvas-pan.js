// Canvas Pan/Drag functionality for Azure Logic Apps-style navigation
(function () {
    'use strict';

    let isDragging = false;
    let startX = 0;
    let startY = 0;
    let scrollLeft = 0;
    let scrollTop = 0;
    let canvasElement = null;
    let initialized = false;

    function initializeCanvasPan() {
        // Clean up previous listeners if they exist
        if (canvasElement) {
            canvasElement.removeEventListener('mousedown', handleMouseDown);
        }
        
        // Find the canvas wrapper element
        canvasElement = document.querySelector('.builder-canvas-wrapper');
        
        if (!canvasElement) {
            canvasElement = document.querySelector('.hierarchy-container');
        }

        if (!canvasElement) {
            console.log('Canvas element not found, will retry...');
            return false;
        }

        console.log('Initializing canvas pan on element:', canvasElement);

        // Remove old listeners first
        document.removeEventListener('mousemove', handleMouseMove);
        document.removeEventListener('mouseup', handleMouseUp);
        document.removeEventListener('mouseleave', handleMouseUp);

        // Add event listeners
        canvasElement.addEventListener('mousedown', handleMouseDown);
        document.addEventListener('mousemove', handleMouseMove);
        document.addEventListener('mouseup', handleMouseUp);
        document.addEventListener('mouseleave', handleMouseUp);
        
        initialized = true;
        console.log('Canvas pan initialized successfully');
        return true;
    }

    function handleMouseDown(e) {
        // Only allow dragging with left mouse button
        if (e.button !== 0) return;

        // Don't start dragging if clicking on interactive elements
        const target = e.target;
        const isInteractive = target.closest('.workflow-node') ||
            target.closest('.workflow-add-btn') ||
            target.closest('.workflow-expand-btn') ||
            target.closest('.btn-node-menu') ||
            target.closest('.node-menu-btn') ||
            target.closest('.zoom-control-btn') ||
            target.closest('.zoom-controls-panel') ||
            target.closest('.context-menu-popup') ||
            target.closest('.btn-toolbar') ||
            target.closest('.btn-toolbar-icon') ||
            target.closest('input') ||
            target.closest('textarea') ||
            target.closest('select') ||
            target.closest('button') ||
            target.closest('a');

        if (isInteractive) {
            return;
        }

        isDragging = true;
        canvasElement.classList.add('dragging');

        startX = e.pageX - canvasElement.offsetLeft;
        startY = e.pageY - canvasElement.offsetTop;
        scrollLeft = canvasElement.scrollLeft;
        scrollTop = canvasElement.scrollTop;

        e.preventDefault();
    }

    function handleMouseMove(e) {
        if (!isDragging) return;

        e.preventDefault();

        const x = e.pageX - canvasElement.offsetLeft;
        const y = e.pageY - canvasElement.offsetTop;
        
        const walkX = (x - startX) * 1.5;
        const walkY = (y - startY) * 1.5;

        canvasElement.scrollLeft = scrollLeft - walkX;
        canvasElement.scrollTop = scrollTop - walkY;
    }

    function handleMouseUp(e) {
        if (!isDragging) return;

        isDragging = false;
        if (canvasElement) {
            canvasElement.classList.remove('dragging');
        }
    }

    // Initialize on DOM content loaded
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function() {
            setTimeout(initializeCanvasPan, 250);
        });
    } else {
        setTimeout(initializeCanvasPan, 250);
    }

    // Reinitialize on Blazor navigation (for SPA)
    if (window.Blazor) {
        window.Blazor.addEventListener('enhancedload', function () {
            console.log('Blazor enhanced load detected');
            setTimeout(initializeCanvasPan, 300);
        });
    }

    // Listen for enhanced navigation events
    window.addEventListener('enhancedload', function () {
        console.log('Enhanced load event detected');
        setTimeout(initializeCanvasPan, 300);
    });

    // Mutation observer to detect when canvas element is added
    const observer = new MutationObserver(function(mutations) {
        if (!initialized || !canvasElement || !document.body.contains(canvasElement)) {
            console.log('Canvas element changed, reinitializing...');
            initializeCanvasPan();
        }
    });

    // Start observing when DOM is ready
    if (document.body) {
        observer.observe(document.body, {
            childList: true,
            subtree: true
        });
    } else {
        document.addEventListener('DOMContentLoaded', function() {
            observer.observe(document.body, {
                childList: true,
                subtree: true
            });
        });
    }

    // Export functions for manual initialization if needed
    window.canvasPan = {
        initialize: initializeCanvasPan,
        isInitialized: function() { return initialized; }
    };

    console.log('Canvas pan script loaded');
})();
