/* Bootstrap for the stand-alone /friends page (no team context). */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  const root = C.mountFriends(document.getElementById("friends-root"));
  C.hub.start();
  // Links from the sidebar (/friends?dm=<userId>&name=…) open that conversation straight away.
  const dm = UI.getParam("dm");
  if (dm && root && root.openDm) root.openDm(dm, UI.getParam("name") || "Direct message");
  C.on("ConnectionState", (state) => {
    const badge = document.getElementById("friends-conn");
    if (badge) { badge.textContent = state === "connected" ? "Live" : state === "reconnecting" ? "Reconnecting…" : "Offline"; badge.className = "badge " + (state === "connected" ? "badge-success" : ""); }
  });
})();
