// Similar tasters: highlight the rows of the selected taster.
(function () {
  var selector = document.getElementById('taster-highlight');
  if (!selector) return;
  selector.addEventListener('change', function () {
    var selectedTaster = this.value;
    document.querySelectorAll('#similar-tasters-table tbody tr').forEach(function (row) {
      var taster1Cell = row.querySelector('.taster1');
      var taster2Cell = row.querySelector('.taster2');
      var taster1 = taster1Cell ? taster1Cell.textContent : '';
      var taster2 = taster2Cell ? taster2Cell.textContent : '';
      row.classList.toggle('highlighted', !!selectedTaster && (taster1 === selectedTaster || taster2 === selectedTaster));
    });
  });
})();
