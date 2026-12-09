/* Bootstrap for the stand-alone /friends page (no team context). */
(function () {
  "use strict";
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
