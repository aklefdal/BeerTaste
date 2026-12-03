// Firebase login widget. Settings and texts come from this script tag's data- attributes.
// The widget is built with DOM methods (never innerHTML): the display name comes from the Google account.
(function () {
  var config = document.currentScript.dataset;
  firebase.initializeApp({ apiKey: config.apiKey, authDomain: config.authDomain, projectId: config.projectId });

  async function createServerSession(user) {
    var idToken = await user.getIdToken();
    await fetch('/auth/session', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ idToken: idToken })
    });
  }

  async function deleteServerSession() {
    await fetch('/auth/logout', { method: 'POST' });
  }

  function actionLink(text, onClick) {
    var link = document.createElement('a');
    link.href = '#';
    link.textContent = text;
    link.addEventListener('click', function (e) {
      e.preventDefault();
      onClick();
    });
    return link;
  }

  firebase.auth().onAuthStateChanged(async function (user) {
    var loginWidget = document.getElementById('login-widget');
    if (user) {
      await createServerSession(user);
      var name = document.createElement('span');
      name.className = 'user-name';
      name.textContent = user.displayName || user.email;
      var logout = actionLink(config.logoutText, async function () {
        await deleteServerSession();
        firebase.auth().signOut();
      });
      loginWidget.replaceChildren(name, ' ', logout);
    } else {
      var login = actionLink(config.loginText, function () {
        firebase.auth().signInWithPopup(new firebase.auth.GoogleAuthProvider());
      });
      loginWidget.replaceChildren(login);
    }
  });
})();
