// Language switching: store the chosen language in a cookie and reload.
(function () {
  var selector = document.getElementById('language-selector');
  if (!selector) return;
  selector.addEventListener('change', function () {
    var expiryDate = new Date();
    expiryDate.setFullYear(expiryDate.getFullYear() + 1);
    document.cookie = 'beertaste-language=' + this.value + '; expires=' + expiryDate.toUTCString() + '; path=/; SameSite=Lax';
    location.reload();
  });
})();
