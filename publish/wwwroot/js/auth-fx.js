/* Login / Register effects (GSAP):
   1) a snake slithers across the screen width and settles into the favicon shape behind the form
   2) Bemo: eyes follow the pointer / the text being typed, and he reacts + talks while the user fills the inputs.
   Progressive enhancement: if GSAP fails to load the forms still work. */
(function () {
  "use strict";

  var gsap = window.gsap;
  var bemoEl = document.getElementById("bemo");
  if (!gsap || !bemoEl) return;

  var reduce = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  var page = document.body.dataset.page || "login";
  var $ = function (id) { return document.getElementById(id); };

  /* ------------------------------------------------------------------ */
  /* 1) Snake: slithers across the whole width, ends as the favicon shape */
  /* ------------------------------------------------------------------ */
  (function snake() {
    var body = $("ffSnakeBody");
    var shadow = $("ffSnakeShadow");
    var group = $("ffSnakeGroup");
    if (!body || !shadow) return;

    // Path that crosses the screen from the left edge to the right edge and comes back to the centre.
    var travel =
      "M -150 720 C 100 520, 250 920, 500 720 S 900 520, 1150 720 S 1500 900, 1750 650 " +
      "C 1900 480, 1500 120, 1250 140 C 1100 150, 1000 150, 1239 150";
    // The favicon curl (centred in the 1600x900 box, behind the card).
    var favicon =
      "C 1047 133, 831 234, 819 366 C 812 479, 975 479, 1083 426 C 951 486, 807 570, 843 654 C 879 726, 975 714, 975 685 C 903 810, 687 810, 579 666 C 471 522, 483 330, 615 234 C 711 162, 831 162, 903 198";

    var d = travel + " " + favicon;
    body.setAttribute("d", d);
    shadow.setAttribute("d", d);

    var ns = "http://www.w3.org/2000/svg";
    var probe = document.createElementNS(ns, "path");
    probe.setAttribute("d", "M 1239 150 " + favicon);
    var faviconLen = probe.getTotalLength();
    var total = body.getTotalLength();

    // A dash window as long as the favicon shape that travels along the path.
    var dash = faviconLen + " " + (total + faviconLen);
    [body, shadow].forEach(function (p) { p.style.strokeDasharray = dash; });

    var startOffset = faviconLen;            // window completely before the path start
    var endOffset = -(total - faviconLen);   // window sits on the last "faviconLen" units = the favicon shape

    if (reduce) {
      [body, shadow].forEach(function (p) { p.style.strokeDashoffset = endOffset; });
      return;
    }

    var duration = Math.min(9, Math.max(5.5, window.innerWidth / 260)); // wider screen => longer trip
    gsap.set([body, shadow], { strokeDashoffset: startOffset });
    gsap.to([body, shadow], {
      strokeDashoffset: endOffset,
      duration: duration,
      ease: "power1.inOut",
      delay: 0.2,
      onComplete: function () {
        // gentle floating + a little parallax with the pointer once it settled
        gsap.to(group, { y: -10, duration: 3.2, yoyo: true, repeat: -1, ease: "sine.inOut" });
        if (window.matchMedia("(pointer: fine)").matches) {
          var qx = gsap.quickTo(body.parentNode, "x", { duration: 1.2, ease: "power2.out" });
          window.addEventListener("pointermove", function (e) {
            qx((e.clientX / window.innerWidth - 0.5) * 18);
          });
        }
      }
    });
  })();

  /* ------------------------------------------------------------------ */
  /* 2) Bemo                                                             */
  /* ------------------------------------------------------------------ */
  var lang = (document.documentElement.lang || "en").slice(0, 2);
  var TEXT = {
    ar: {
      helloLogin: ["أهلاً! أنا بيمو 👋", "وحشتنا! سجّل دخولك"],
      helloRegister: ["أهلاً! أنا بيمو 👋", "يلا نعمل حساب جديد ✨"],
      focusEmail: "اكتب إيميلك 📧",
      typing: ["ماشي.. كمّل ✍️", "أنا بتابع 👀", "تمام تمام.."],
      emailOk: "إيميل حلو 👌",
      emailBad: "الإيميل شكله ناقص.. راجعه 🤔",
      focusName: "اسمك إيه؟ 😊",
      nameOk: "اسم جميل! 😍",
      focusPass: "مش هبص.. أوعدك 🙈",
      passLogin: "سرّك في بير 🤐",
      passWeak: "ضعيفة شوية 😬",
      passFair: "كويسة.. زوّد رموز وأرقام",
      passStrong: "قوية جداً 💪",
      peek: "طيب هبص بسرعة 👀",
      focusConfirm: "اكتبها تاني للتأكيد 🔁",
      mismatch: "مش متطابقتين 😅",
      match: "تمام كده 🎉",
      submit: "يلا بينا! 🚀",
      error: "فيه مشكلة.. راجع بياناتك 😟",
      sleep: "zzz...",
      wake: "آه؟ رجعت! 😄",
      tickle: ["هههه دغدغة! 😆", "كفاية! 🤭", "أنا بيمو 💜"]
    },
    en: {
      helloLogin: ["Hi! I'm Bemo 👋", "Welcome back! Sign in"],
      helloRegister: ["Hi! I'm Bemo 👋", "Let's create your account ✨"],
      focusEmail: "Type your email 📧",
      typing: ["Go on ✍️", "I'm watching 👀", "Nice, keep going.."],
      emailOk: "Nice email 👌",
      emailBad: "That email looks incomplete 🤔",
      focusName: "What's your name? 😊",
      nameOk: "Lovely name! 😍",
      focusPass: "I won't look, promise 🙈",
      passLogin: "Your secret is safe 🤐",
      passWeak: "A bit weak 😬",
      passFair: "Okay, add symbols & numbers",
      passStrong: "Super strong 💪",
      peek: "Just a quick peek 👀",
      focusConfirm: "Type it again to confirm 🔁",
      mismatch: "They don't match 😅",
      match: "Perfect match 🎉",
      submit: "Let's go! 🚀",
      error: "Something's off.. check it 😟",
      sleep: "zzz...",
      wake: "Oh? You're back! 😄",
      tickle: ["Hehe, tickles! 😆", "Stop it! 🤭", "I'm Bemo 💜"]
    }
  };
  var M = TEXT[lang] || TEXT.en;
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
  function cover(on, peek) {
    if (covering === on && !peek) return;
    covering = on;
    if (on) {
      setFace("open");
      gsap.to(els.armL, { x: 40, y: -44, rotation: 0, duration: dur(0.3), ease: "back.out(1.6)" });
      gsap.to(els.armR, { x: -40, y: -44, rotation: 0, duration: dur(0.3), ease: "back.out(1.6)" });
      gsap.to(els.eyes, { autoAlpha: 0, duration: dur(0.15), delay: 0.12 });
    } else {
      gsap.to(els.eyes, { autoAlpha: 1, duration: dur(0.1) });
      gsap.to(els.armL, { x: 0, y: 0, rotation: 14, duration: dur(0.3), ease: "power2.out" });
      gsap.to(els.armR, { x: 0, y: 0, rotation: -14, duration: dur(0.3), ease: "power2.out" });
    }
  }
  function peekOnce() {
    // lift one arm a little so one eye peeks out
    gsap.to(els.eyes, { autoAlpha: 1, duration: dur(0.1) });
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

  bemoEl.addEventListener("click", function () {
    wakeUp();
    setFace("happy");
    say(pick(M.tickle), { force: true });
    if (!reduce) gsap.fromTo(els.root, { rotation: -6 }, { rotation: 0, duration: 0.6, ease: "elastic.out(1.2,0.3)", transformOrigin: "50% 100%" });
    setTimeout(function () { if (!covering && !sleeping) setFace("open"); }, 1200);
  });

  /* ----- entrance ----- */
  var card = document.querySelector(".sl-card");
  if (card && !reduce) gsap.from(card, { autoAlpha: 0, y: 24, duration: 0.6, ease: "power3.out" });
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
