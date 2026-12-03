// Scoring page progressive enhancement: save a tapped score with fetch and update the page in place.
// Without JavaScript (or without SubmitEvent.submitter) the form posts normally.
(function () {
  var form = document.getElementById('score-form');
  var status = document.getElementById('status');
  if (!form || !status || !window.fetch || !window.FormData) return;
  function announce(text, cls) {
    status.textContent = '';
    status.className = 'status ' + cls;
    setTimeout(function () { status.textContent = text; }, 50);
  }
  form.addEventListener('submit', function (e) {
    var button = e.submitter;
    if (!button || button.name !== 'value') return;
    e.preventDefault();
    var data = new FormData(form);
    data.set('value', button.value);
    fetch(form.action, { method: 'POST', body: data, headers: { 'Accept': 'application/json' }, credentials: 'same-origin' })
      .then(function (r) { return r.json().then(function (body) { return { ok: r.ok, body: body }; }); })
      .then(function (res) {
        if (!res.ok) { announce(res.body.error || status.dataset.errorText, 'error'); return; }
        var value = String(res.body.value);
        form.querySelectorAll('button.score').forEach(function (b) {
          b.setAttribute('aria-pressed', b.value === value ? 'true' : 'false');
        });
        var link = document.querySelector('.overview a[data-beer="' + res.body.beerId + '"]');
        if (link) {
          link.classList.add('scored');
          var label = link.querySelector('.visually-hidden');
          if (label) label.textContent = status.dataset.scoredText;
          var mark = link.querySelector('.mark');
          if (mark) mark.textContent = '✓';
        }
        var count = document.getElementById('scored-count');
        if (count && res.body.scoredText) count.textContent = res.body.scoredText;
        announce(res.body.message, 'saved');
      })
      .catch(function () { announce(status.dataset.errorText, 'error'); });
  });
})();
