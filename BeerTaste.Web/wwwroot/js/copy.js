// Copy buttons: <button data-copy="text" data-copied-text="Copied">. Text buttons show the "copied" text for 2 s;
// icon buttons (class icon-button) get class "copied" (CSS swaps the icon) and "copied" as their name and tooltip.
document.documentElement.classList.add('js');
document.querySelectorAll('button[data-copy]').forEach(function (b) {
  var timer = null;
  var isIcon = b.classList.contains('icon-button');
  var originalText = b.textContent;
  var originalLabel = b.getAttribute('aria-label');
  var originalTitle = b.getAttribute('title');
  b.addEventListener('click', function () {
    if (!navigator.clipboard) return;
    navigator.clipboard.writeText(b.dataset.copy).then(function () {
      if (isIcon) {
        b.classList.add('copied');
        b.setAttribute('aria-label', b.dataset.copiedText);
        b.setAttribute('title', b.dataset.copiedText);
      } else {
        b.textContent = b.dataset.copiedText;
      }
      clearTimeout(timer);
      timer = setTimeout(function () {
        if (isIcon) {
          b.classList.remove('copied');
          if (originalLabel !== null) b.setAttribute('aria-label', originalLabel);
          if (originalTitle !== null) b.setAttribute('title', originalTitle);
        } else {
          b.textContent = originalText;
        }
      }, 2000);
    });
  });
});
