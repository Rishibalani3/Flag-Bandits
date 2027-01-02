// Used by SystemClipboard.cs. Unity's own copy buffer only reaches the browser when the player presses Ctrl+C.
mergeInto(LibraryManager.library, {
  FlagBanditsCopyText: function (textPointer) {
    var text = UTF8ToString(textPointer);
    // Only works shortly after a click, and only on https or localhost. Otherwise the copy event is
    // tried, which Unity answers with its own buffer.
    var fallback = function () { document.execCommand('copy'); };
    if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(text).catch(fallback);
    else fallback();
  },
});
