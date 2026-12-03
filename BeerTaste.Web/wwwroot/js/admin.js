// Admin dashboard: copy buttons and auto-submit of score selects (the Save button is the no-JS fallback).
document.documentElement.classList.add('js');
document.querySelectorAll('select[data-autosubmit]').forEach(function (s) {
  s.addEventListener('change', function () { s.form.submit(); });
});
document.querySelectorAll('button[data-copy]').forEach(function (b) {
  b.addEventListener('click', function () {
    if (!navigator.clipboard) return;
    navigator.clipboard.writeText(b.dataset.copy).then(function () {
      var original = b.textContent;
      b.textContent = b.dataset.copiedText;
      setTimeout(function () { b.textContent = original; }, 2000);
    });
  });
});
