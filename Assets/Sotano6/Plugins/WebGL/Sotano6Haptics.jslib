// Vibración en la versión web (Android). Safari de iPhone no tiene navigator.vibrate: ahí no hace nada.
mergeInto(LibraryManager.library, {
  Sotano6Vibrate: function (ms) {
    try { if (navigator.vibrate) navigator.vibrate(ms); } catch (e) {}
  }
});
