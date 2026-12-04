// Admin dashboard: auto-submit of score selects (the Save button is the no-JS fallback). Copy buttons: copy.js.
document.documentElement.classList.add('js');
document.querySelectorAll('select[data-autosubmit]').forEach(function (s) {
  s.addEventListener('change', function () { s.form.submit(); });
});
