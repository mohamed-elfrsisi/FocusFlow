/* Login / Register effects (GSAP):
   1) a snake slithers into the exact favicon shape behind the form
   2) Bemo: eyes follow the pointer / the text being typed, and he reacts + talks while the user fills the inputs.
   Progressive enhancement: if GSAP fails to load the forms still work. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }

  var gsap = window.gsap;
  var reduce = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  var page = document.body.dataset.page || "login";
  // Text direction, read once: Bemo's bubble leans away from the reading direction.
  var docLang = ((window.FocusFlowI18n && window.FocusFlowI18n.getLang && window.FocusFlowI18n.getLang()) ||
    document.documentElement.getAttribute("lang") || "en").toLowerCase();
  var lang = docLang.indexOf("ar") === 0 ? "ar" : "en";
  var $ = function (id) { return document.getElementById(id); };

  /* ------------------------------------------------------------------ */
  /* 1) Snake: slithers along the favicon ribbon, painted with the real  */
  /*    favicon pixels, so the finished shape is exactly the logo.       */
  /* ------------------------------------------------------------------ */
  (function snake() {
    var canvas = $("ffSnakeCanvas");
    var ctx = canvas && canvas.getContext("2d");
    if (!ctx) return;

    // Centre line of the ribbon on the 512x512 favicon: x, y, half-width (tail to head).
    var PATH = [
      [172,268,17],[178,292,19],[192,309,18],[194,290,19],[186,265,20],[171,240,17],[172,222,16],[188,203,19],
      [214,187,22],[245,180,22],[258,165,18],[232,149,21],[200,144,23],[166,157,27],[141,187,29],[133,228,29],
      [139,276,29],[158,320,28],[188,354,27],[225,374,25],[255,375,24],[272,360,21],[263,343,19],[240,344,20],
      [216,335,21],[207,321,19],[226,304,19],[262,289,22],[300,276,25],[336,262,24],[346,240,22],[327,229,19],
      [296,240,19],[268,260,19],[243,269,19],[222,257,20],[224,232,24],[246,208,28],[285,185,31],[328,163,32],
      [370,146,31],[387,141,29]
    ];

    // Smooth the points (Catmull-Rom) into a dense run of circles.
    var dots = [];
    for (var i = 0; i < PATH.length - 1; i++) {
      var a = PATH[Math.max(i - 1, 0)], b = PATH[i], c = PATH[i + 1], d = PATH[Math.min(i + 2, PATH.length - 1)];
      for (var k = 0; k < 10; k++) {
        var t = k / 10;
        dots.push([0, 1, 2].map(function (j) {
          return 0.5 * (2 * b[j] + (c[j] - a[j]) * t +
            (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t +
            (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t * t * t);
        }));
      }
    }
    dots.push(PATH[PATH.length - 1]);

    var img = new Image();
    var mask = document.createElement("canvas");
    var mctx = mask.getContext("2d");
    var state = { head: gsap && !reduce ? 0 : 1, tail: 0 };

    function render() {
      var size = canvas.width;
      if (!size || !img.complete || !img.naturalWidth) return;
      ctx.globalCompositeOperation = "source-over";
      ctx.clearRect(0, 0, size, size);
      if (state.head >= 1 && state.tail <= 0) { ctx.drawImage(img, 0, 0, size, size); return; }

      var last = dots.length - 1;
      var from = Math.round(state.tail * last), to = Math.round(state.head * last);
      if (to <= from) return;
      var s = size / 512;
      mctx.clearRect(0, 0, size, size);
      mctx.beginPath();
      for (var n = from; n <= to; n++) {
        var x = dots[n][0] * s, y = dots[n][1] * s, r = dots[n][2] * 1.12 * s;
        mctx.moveTo(x + r, y);
        mctx.arc(x, y, r, 0, Math.PI * 2);
      }
      mctx.fill();
      ctx.drawImage(mask, 0, 0);
      ctx.globalCompositeOperation = "source-in";
      ctx.drawImage(img, 0, 0, size, size);
    }

    function resize() {
      var size = Math.round(Math.min(1024, canvas.clientWidth * Math.min(2, window.devicePixelRatio || 1)));
      if (size && size !== canvas.width) {
        canvas.width = canvas.height = mask.width = mask.height = size;
        render();
      }
    }

    img.onload = function () {
      resize();
      render();
      if (!gsap || reduce) return;
      // slither in, rest as the finished logo, slither out, repeat
      gsap.timeline({ repeat: -1, repeatDelay: 0.4, delay: 0.2 })
        .fromTo(state, { head: 0, tail: 0 }, { head: 1, duration: 3.6, ease: "sine.inOut", onUpdate: render })
        .to(state, { tail: 1, duration: 2.6, ease: "sine.inOut", onUpdate: render }, "+=5");
    };
    img.src = "/favicon-512x512.png";

    if (window.ResizeObserver) new ResizeObserver(resize).observe(canvas);
    else window.addEventListener("resize", resize, { passive: true });
  })();

  var bemoEl = $("bemo");
  if (!gsap || !bemoEl) return;

  /* ------------------------------------------------------------------ */
  /* 2) Bemo                                                             */
  /* ------------------------------------------------------------------ */
  // Bemo's lines come from the shared key set, so they follow the same tone as the rest of the UI.
  var M = {
    helloLogin: [T("Bemo.Hi"), T("Bemo.WelcomeBack")],
    helloRegister: [T("Bemo.Hi"), T("Bemo.CreateAccount")],
    focusEmail: T("Bemo.TypeEmail"),
    typing: [T("Bemo.GoOn"), T("Bemo.Watching"), T("Bemo.KeepGoing")],
    emailOk: T("Bemo.NiceEmail"),
    emailBad: T("Bemo.EmailIncomplete"),
    focusName: T("Bemo.YourName"),
    nameOk: T("Bemo.LovelyName"),
    focusPass: T("Bemo.WontLook"),
    passLogin: T("Bemo.SecretSafe"),
    passWeak: T("Bemo.Weak"),
    passFair: T("Bemo.AddSymbols"),
    passStrong: T("Bemo.Strong"),
    peek: T("Bemo.QuickPeek"),
    focusConfirm: T("Bemo.TypeAgain"),
    mismatch: T("Bemo.NoMatch"),
    match: T("Bemo.PerfectMatch"),
    submit: T("Bemo.LetsGo"),
    error: T("Bemo.SomethingOff"),
    sleep: "zzz...",
    wake: T("Bemo.YoureBack"),
    tickle: [T("Bemo.Tickles"), T("Bemo.StopIt"), T("Bemo.IAmBemo")]
  };

  var pick = function (arr) { return arr[Math.floor(Math.random() * arr.length)]; };
  var dur = function (n) { return reduce ? 0 : n; };

  var els = {
    root: $("bemoRoot"), eyes: $("bemoEyes"),
    open: $("bemoEyesOpen"), happy: $("bemoEyesHappy"), closed: $("bemoEyesClosed"),
    eyeL: $("bemoEyeL"), eyeR: $("bemoEyeR"), glintL: $("bemoGlintL"), glintR: $("bemoGlintR"),
    armL: $("bemoArmL"), armR: $("bemoArmR"), antenna: $("bemoAntenna"), bulb: $("bemoBulb"),
    bubble: $("bemoBubble")
  };

  gsap.set(els.armL, { rotation: 14 });
  gsap.set(els.armR, { rotation: -14 });
  gsap.set(els.antenna, { transformOrigin: "50% 100%" });

  /* ----- speech bubble ----- */
  var bubbleTimer = null, lastSay = 0, lastText = "";
  function say(text, opts) {
    opts = opts || {};
    var now = Date.now();
    if (!opts.force && (text === lastText && now - lastSay < 4000)) return;
    if (!opts.force && now - lastSay < 900) return;
    lastSay = now; lastText = text;
    els.bubble.textContent = text;
    gsap.killTweensOf(els.bubble);
    gsap.fromTo(els.bubble,
      { autoAlpha: 0, scale: 0.85, transformOrigin: lang === "ar" ? "100% 50%" : "0% 50%" },
      { autoAlpha: 1, scale: 1, duration: dur(0.25), ease: "back.out(2)" });
    clearTimeout(bubbleTimer);
    if (opts.hold !== true) {
      bubbleTimer = setTimeout(function () {
        gsap.to(els.bubble, { autoAlpha: 0, duration: dur(0.3) });
      }, opts.ms || 3400);
    }
  }

  /* ----- faces ----- */
  var face = "open";
  function setFace(name) {
    if (face === name) return;
    face = name;
    gsap.to(els.open, { autoAlpha: name === "open" ? 1 : 0, duration: dur(0.1) });
    gsap.to(els.happy, { autoAlpha: name === "happy" ? 1 : 0, duration: dur(0.1) });
    gsap.to(els.closed, { autoAlpha: name === "closed" ? 1 : 0, duration: dur(0.1) });
  }
  function happyMoment(ms) {
    setFace("happy");
    if (!reduce) {
      gsap.fromTo(els.root, { y: 0 }, { y: -12, duration: 0.16, yoyo: true, repeat: 1, ease: "power2.out" });
      gsap.fromTo(els.bulb, { scale: 1 }, { scale: 1.4, duration: 0.18, yoyo: true, repeat: 1, transformOrigin: "50% 50%" });
    }
    setTimeout(function () { if (!covering && !sleeping) setFace("open"); }, ms || 1300);
  }
  function wiggleNo() {
    if (reduce) return;
    gsap.fromTo(els.root, { x: 0 }, { x: 6, duration: 0.07, yoyo: true, repeat: 5, ease: "sine.inOut", onComplete: function () { gsap.set(els.root, { x: 0 }); } });
  }

  /* ----- arms ----- */
  var covering = false;
  // One place decides whether the eyes are on screen. Every call cancels the previous
  // tween, so a delayed hide can never land after a newer show (that left Bemo blind).
  function eyes(on, delay) {
    gsap.killTweensOf(els.eyes);
    gsap.to(els.eyes, { autoAlpha: on ? 1 : 0, duration: dur(on ? 0.1 : 0.15), delay: dur(delay || 0) });
  }
  function cover(on, peek) {
    if (covering === on && !peek) {
      // A click can leave the eyes hidden while `covering` is already false; heal that.
      if (!on) eyes(true);
      return;
    }
    covering = on;
    if (on) {
      setFace("open");
      gsap.to(els.armL, { x: 40, y: -44, rotation: 0, duration: dur(0.3), ease: "back.out(1.6)" });
      gsap.to(els.armR, { x: -40, y: -44, rotation: 0, duration: dur(0.3), ease: "back.out(1.6)" });
      eyes(false, 0.12);
    } else {
      eyes(true);
      gsap.to(els.armL, { x: 0, y: 0, rotation: 14, duration: dur(0.3), ease: "power2.out" });
      gsap.to(els.armR, { x: 0, y: 0, rotation: -14, duration: dur(0.3), ease: "power2.out" });
    }
  }
  function peekOnce() {
    // lift one arm a little so one eye peeks out
    eyes(true);
    gsap.to(els.armR, { x: -22, y: -26, rotation: -30, duration: dur(0.25), ease: "power2.out" });
  }
  function wave() {
    if (reduce) return;
    gsap.timeline()
      .to(els.armR, { x: 4, y: -42, rotation: -35, duration: 0.25, ease: "power2.out" })
      .to(els.armR, { rotation: -10, duration: 0.15, yoyo: true, repeat: 5 })
      .to(els.armR, { x: 0, y: 0, rotation: -14, duration: 0.3, ease: "power2.inOut" });
  }

  /* ----- eyes follow ----- */
  var MAX_X = 9, MAX_Y = 6;
  var qEx = gsap.quickTo(els.eyes, "x", { duration: 0.25, ease: "power2.out" });
  var qEy = gsap.quickTo(els.eyes, "y", { duration: 0.25, ease: "power2.out" });
  var qTilt = gsap.quickTo(els.root, "rotation", { duration: 0.5, ease: "power2.out", transformOrigin: "50% 100%" });
  var look = { x: 0, y: 0 };
  var typingUntil = 0;

  function lookAt(cx, cy) {
    var r = bemoEl.getBoundingClientRect();
    var ex = r.left + r.width / 2, ey = r.top + r.height * 0.5;
    var dx = cx - ex, dy = cy - ey;
    var dist = Math.hypot(dx, dy) || 1;
    var k = Math.min(1, dist / 260);
    var nx = (dx / dist) * k, ny = (dy / dist) * k;
    look.x = nx; look.y = ny;
    qEx(nx * MAX_X); qEy(ny * MAX_Y); qTilt(nx * 3);
  }
  if (!reduce) {
    window.addEventListener("pointermove", function (e) {
      wakeUp();
      if (Date.now() < typingUntil) return; // while typing he watches the text instead
      lookAt(e.clientX, e.clientY);
    });
    window.addEventListener("pointerleave", function () { qEx(0); qEy(0); qTilt(0); });
  }

  function watchInput(input) {
    var r = input.getBoundingClientRect();
    var isPwd = input.type === "password";
    var ratio = isPwd ? 0.5 : Math.min(1, (input.value.length || 0) / 26);
    lookAt(r.left + 24 + (r.width - 48) * ratio, r.top + r.height / 2);
  }

  /* ----- blinking + sleeping ----- */
  var sleeping = false, idleTimer = null;
  function blink() {
    if (sleeping || covering || face !== "open") return;
    gsap.to([els.eyeL, els.eyeR, els.glintL, els.glintR], {
      scaleY: 0.08, duration: 0.07, yoyo: true, repeat: 1, transformOrigin: "50% 50%", ease: "none"
    });
  }
  function scheduleBlink() {
    setTimeout(function () { blink(); scheduleBlink(); }, 2200 + Math.random() * 3200);
  }
  function resetIdle() {
    clearTimeout(idleTimer);
    idleTimer = setTimeout(fallAsleep, 25000);
  }
  function fallAsleep() {
    if (sleeping) return;
    sleeping = true;
    cover(false);
    setFace("closed");
    gsap.to(els.root, { y: 6, scaleY: 0.96, duration: dur(0.6), transformOrigin: "50% 100%" });
    say(M.sleep, { force: true, hold: true });
  }
  function wakeUp() {
    resetIdle();
    if (!sleeping) return;
    sleeping = false;
    setFace("open");
    gsap.to(els.root, { y: 0, scaleY: 1, duration: dur(0.3) });
    say(M.wake, { force: true });
    happyMoment(1000);
  }

  /* ----- wire up the form fields ----- */
  var emailRe = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;
  var form = document.querySelector("form.sl-form");
  var inputs = form ? Array.prototype.slice.call(form.querySelectorAll("input:not([type=hidden])")) : [];

  function isConfirm(el) { return /confirm/i.test(el.name || el.id); }
  function isName(el) { return /fullname/i.test(el.name || el.id); }
  function isEmail(el) { return el.type === "email" || /email/i.test(el.name || el.id); }
  function isPassword(el) { return !isConfirm(el) && /password/i.test(el.name || el.id); }

  function strength(v) {
    var s = 0;
    if (v.length >= 8) s++;
    if (/\p{Lu}/u.test(v) && /\p{Ll}/u.test(v)) s++;
    if (/\d/.test(v)) s++;
    if (/[^\p{L}\d]/u.test(v)) s++;
    return s;
  }

  inputs.forEach(function (el) {
    var passwordLike = isPassword(el) || isConfirm(el);

    el.addEventListener("focus", function () {
      wakeUp();
      typingUntil = Date.now() + 2500;
      if (passwordLike) {
        cover(el.type === "password");
        if (isConfirm(el)) say(M.focusConfirm, { force: true });
        else say(page === "login" ? M.passLogin : M.focusPass, { force: true });
        return;
      }
      cover(false);
      watchInput(el);
      if (isEmail(el)) say(M.focusEmail, { force: true });
      else if (isName(el)) say(M.focusName, { force: true });
    });

    el.addEventListener("input", function () {
      wakeUp();
      typingUntil = Date.now() + 1800;
      var v = el.value;

      if (passwordLike) {
        if (el.type !== "password") { watchInput(el); }
        if (isConfirm(el)) {
          var pw = form.querySelector("[data-password-input]");
          if (pw && v.length && pw.value.length) {
            if (v === pw.value) { say(M.match); happyMoment(1500); }
            else if (pw.value.startsWith(v)) { /* still typing the same thing */ }
            else { say(M.mismatch); wiggleNo(); }
          }
        } else if (page === "register" && v.length >= 3) {
          var sc = strength(v);
          if (sc <= 1) say(M.passWeak);
          else if (sc === 2 || sc === 3) say(M.passFair);
          else { say(M.passStrong); happyMoment(1300); }
        }
        return;
      }

      watchInput(el);
      if (isEmail(el)) {
        if (emailRe.test(v)) { say(M.emailOk); happyMoment(1100); }
        else if (v.length % 5 === 0) say(pick(M.typing));
      } else if (isName(el)) {
        if (v.trim().length === 3) { say(M.nameOk); happyMoment(1200); }
        else if (v.length % 6 === 0) say(pick(M.typing));
      }
    });

    el.addEventListener("blur", function () {
      if (passwordLike) {
        // moving to another password field keeps him covered through that field's own focus handler
        setTimeout(function () {
          var a = document.activeElement;
          if (!(a && inputs.indexOf(a) > -1 && (isPassword(a) || isConfirm(a)) && a.type === "password")) cover(false);
        }, 0);
      }
      if (isEmail(el) && el.value && !emailRe.test(el.value)) { say(M.emailBad, { force: true }); wiggleNo(); }
    });
  });

  // "Show / Hide" password button: Bemo peeks while the password is visible.
  document.querySelectorAll("[data-toggle-password]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      setTimeout(function () {
        var input = btn.closest(".input-wrap").querySelector("input");
        if (input.type === "text") { peekOnce(); say(M.peek, { force: true }); }
        else if (document.activeElement === input || document.activeElement === btn) { cover(true, true); }
      }, 0);
    });
  });

  if (form) {
    form.addEventListener("submit", function () {
      cover(false);
      setFace("happy");
      say(M.submit, { force: true });
    });
  }

  // A click anywhere that does not land on a masked password field brings his eyes back.
  // Focus can move to a button or to nothing at all, and then no blur handler ran.
  document.addEventListener("pointerdown", function () {
    setTimeout(function () {
      var active = document.activeElement;
      var masked = active && active.tagName === "INPUT" && inputs.indexOf(active) > -1 &&
        (isPassword(active) || isConfirm(active)) && active.type === "password";
      if (!masked) cover(false);
    }, 0);
  }, true);

  bemoEl.addEventListener("click", function () {
    wakeUp();
    setFace("happy");
    say(pick(M.tickle), { force: true });
    if (!reduce) gsap.fromTo(els.root, { rotation: -6 }, { rotation: 0, duration: 0.6, ease: "elastic.out(1.2,0.3)", transformOrigin: "50% 100%" });
    setTimeout(function () { if (!covering && !sleeping) setFace("open"); }, 1200);
  });

  /* ----- entrance ----- */
  var card = document.querySelector(".sl-card");
  if (card && !reduce) gsap.from(card, { autoAlpha: 0, y: 24, duration: 0.6, ease: "power3.out", clearProps: "transform,opacity,visibility" });
  if (!reduce) {
    gsap.from(bemoEl, { y: -40, autoAlpha: 0, duration: 0.7, ease: "bounce.out", delay: 0.25 });
    gsap.to(els.antenna, { rotation: 6, duration: 1.4, yoyo: true, repeat: -1, ease: "sine.inOut" });
    scheduleBlink();
  }

  var hasError = document.querySelector(".sl-alert.error, .sl-error:not(:empty)");
  setTimeout(function () {
    if (hasError) {
      say(M.error, { force: true, ms: 4500 });
      wiggleNo();
    } else {
      say(page === "register" ? pick(M.helloRegister) : pick(M.helloLogin), { force: true });
      wave();
    }
  }, reduce ? 0 : 900);

  resetIdle();
})();
