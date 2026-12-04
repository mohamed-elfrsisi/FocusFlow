/* OAuth callback now completes with a server-issued HttpOnly cookie. */
(function () {
  "use strict";
  const params = new URLSearchParams(location.hash.replace(/^#/, ""));
  const error = params.get("error");
  const next = params.get("next");
  const loading = document.getElementById("oauth-loading");
  const failure = document.getElementById("oauth-failure");
  const message = document.getElementById("oauth-error");
  function fail(text) { loading.hidden = true; failure.hidden = false; message.textContent = text; }
  if (error) { fail(error); return; }
  Api.get("/auth/me", { allowUnauthorized: true }).then((user) => {
    Api.setSession(user);
    const target = next && next.startsWith("/") && !next.startsWith("//") ? next : "dashboard.html";
    location.replace(target);
  }).catch(() => fail("We couldn't finish signing you in. Please try again."));
})();
