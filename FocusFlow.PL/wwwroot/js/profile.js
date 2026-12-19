/* Profile: account details, avatar, password change and account deletion. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }

  const loading = document.getElementById("profile-loading");
  const errorBox = document.getElementById("profile-error");
  const content = document.getElementById("profile-content");
  const avatarBox = document.getElementById("profile-avatar");
  const banner = document.getElementById("profile-banner");
  const changeCoverButton = document.getElementById("change-cover");
  const coverInput = document.getElementById("cover-input");
  const bioInput = document.getElementById("bio");
  const bioCount = document.getElementById("bio-count");
  const viewPublicLink = document.getElementById("view-public-profile");
  const displayName = document.getElementById("profile-display-name");
  const displayEmail = document.getElementById("profile-display-email");
  const profileForm = document.getElementById("profile-form");
  const fullNameInput = document.getElementById("full-name");
  const emailInput = document.getElementById("email");
  const notificationsInput = document.getElementById("email-notifications");
  const saveProfileButton = document.getElementById("save-profile");
  const changePictureButton = document.getElementById("change-picture");
  const pictureInput = document.getElementById("picture-input");
  const passwordForm = document.getElementById("password-form");
  const currentPassword = document.getElementById("current-password");
  const newPassword = document.getElementById("new-password");
  const confirmPassword = document.getElementById("confirm-password");
  const changePasswordButton = document.getElementById("change-password");
  const deleteButton = document.getElementById("delete-account");
  const logoutButton = document.getElementById("logout");
  const themePrefs = document.getElementById("pref-theme");
  const langPrefs = document.getElementById("pref-lang");

  let profile = null;
  let avatarVersion = 0;
  let coverVersion = 0;

  function setStoredUser(updated) {
    const current = Api.getUser() || {};
    Api.setUser(Object.assign({}, current, {
      userId: updated.userId,
      name: updated.fullName,
      fullName: updated.fullName,
      email: updated.email,
      profileImageUrl: updated.profileImageUrl
    }));
  }

  function renderAvatar() {
    UI.clear(avatarBox);
    let url = profile.profileImageUrl;
    if (url && avatarVersion) {
      url += (url.indexOf("?") >= 0 ? "&" : "?") + "v=" + avatarVersion;
    }
    avatarBox.appendChild(UI.avatarElement({
      userId: profile.userId,
      name: profile.fullName,
      avatarUrl: url
    }, "avatar-xl"));
  }

  /** Cover banner: the uploaded cover when there is one, otherwise a hue derived from the user id. */
  function renderBanner() {
    if (!banner || !profile) return;
    const id = profile.userId || "focusflow";
    let hue = 0;
    for (let i = 0; i < id.length; i += 1) {
      hue = (hue * 31 + id.charCodeAt(i)) % 360;
    }
    banner.style.backgroundImage =
      "linear-gradient(135deg, hsl(" + hue + " 58% 46%), hsl(" + ((hue + 46) % 360) + " 54% 32%))";
    if (!profile.coverUrl) return;

    let path = profile.coverUrl.startsWith("/api") ? profile.coverUrl.slice(4) : profile.coverUrl;
    if (coverVersion) path += (path.indexOf("?") >= 0 ? "&" : "?") + "v=" + coverVersion;
    Api.fetchBlob(path)
      .then((blob) => {
        const url = URL.createObjectURL(blob);
        banner.style.backgroundImage = "url(\"" + url + "\")";
        banner.style.backgroundSize = "cover";
        banner.style.backgroundPosition = "center";
      })
      .catch(() => { /* keep the generated banner */ });
  }

  function renderBio() {
    if (!bioInput) return;
    bioInput.value = profile.bio || "";
    if (bioCount) bioCount.textContent = bioInput.value.length + "/190";
  }

  function getStoredTheme() {
    try { return localStorage.getItem("ff_admin_theme") === "dark" ? "dark" : "light"; } catch { return "light"; }
  }

  function getStoredLang() {
    try { return localStorage.getItem("ff_lang") === "ar" ? "ar" : "en"; } catch { return "en"; }
  }

  function syncPreferences() {
    const theme = getStoredTheme();
    const lang = getStoredLang();
    if (themePrefs) themePrefs.querySelectorAll("button").forEach((button) => {
      button.classList.toggle("active", button.dataset.theme === theme);
      button.setAttribute("aria-pressed", String(button.dataset.theme === theme));
    });
    if (langPrefs) langPrefs.querySelectorAll("button").forEach((button) => {
      button.classList.toggle("active", button.dataset.lang === lang);
      button.setAttribute("aria-pressed", String(button.dataset.lang === lang));
    });
  }

  if (themePrefs) {
    themePrefs.addEventListener("click", (event) => {
      const button = event.target.closest("button[data-theme]");
      if (!button) return;
      if (window.App && App.setTheme) App.setTheme(button.dataset.theme);
      syncPreferences();
    });
  }

  if (langPrefs) {
    langPrefs.addEventListener("click", (event) => {
      const button = event.target.closest("button[data-lang]");
      if (!button) return;
      if (window.FocusFlowI18n) window.FocusFlowI18n.applyLang(button.dataset.lang);
      syncPreferences();
    });
  }

  window.addEventListener("ff:langchange", syncPreferences);
  syncPreferences();

  function fillProfile() {
    displayName.textContent = profile.fullName;
    displayEmail.textContent = profile.email;
    fullNameInput.value = profile.fullName;
    emailInput.value = profile.email;
    notificationsInput.checked = Boolean(profile.emailNotificationsEnabled);
    renderAvatar();
    renderBanner();
    renderBio();
    if (viewPublicLink) viewPublicLink.href = "/u/" + encodeURIComponent(profile.userId);
    document.title = profile.fullName + " — Focus Flow";
  }

  async function loadProfile() {
    loading.hidden = false;
    errorBox.hidden = true;
    content.hidden = true;
    try {
      profile = await Api.get("/profile");
      fillProfile();
      fillUserId();
      loading.hidden = true;
      content.hidden = false;
    } catch (error) {
      loading.hidden = true;
      content.hidden = true;
      errorBox.hidden = false;
      UI.clear(errorBox);
      errorBox.appendChild(UI.errorBlock(error.message, loadProfile));
    }
  }

  function fillUserId() {
    const code = document.getElementById("profile-user-id");
    if (code && profile) code.textContent = profile.userId;
  }
  const copyIdButton = document.getElementById("copy-user-id");
  const copyLinkButton = document.getElementById("copy-friend-link");
  const addFriendButton = document.getElementById("add-friend-open");
  if (copyIdButton) copyIdButton.addEventListener("click", () => window.App.copyText(profile.userId, T("Shell.IdCopied")));
  if (copyLinkButton) copyLinkButton.addEventListener("click", () => window.App.copyText(window.App.friendLink(profile.userId), T("Shell.FriendLinkCopied")));
  if (addFriendButton) addFriendButton.addEventListener("click", () => window.App.openAddPeople());

  profileForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    UI.clearFieldErrors(profileForm);
    const fullName = fullNameInput.value.trim();
    if (fullName.length < 2 || fullName.length > 100) {
      UI.showFieldError(fullNameInput, T("Profile.NameInvalid"));
      fullNameInput.focus();
      return;
    }

    UI.setLoading(saveProfileButton, true, T("Common.Saving"));
    try {
      profile = await Api.put("/profile", {
        fullName,
        emailNotificationsEnabled: notificationsInput.checked,
        bio: bioInput ? bioInput.value : null
      });
      setStoredUser(profile);
      displayName.textContent = profile.fullName;
      notificationsInput.checked = Boolean(profile.emailNotificationsEnabled);
      if (window.App && App.refreshUser) App.refreshUser();
      UI.toast(T("Profile.Updated"), "success");
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      UI.setLoading(saveProfileButton, false);
    }
  });

  if (bioInput) {
    bioInput.addEventListener("input", () => {
      if (bioCount) bioCount.textContent = bioInput.value.length + "/190";
    });
  }

  if (changeCoverButton && coverInput) {
    changeCoverButton.addEventListener("click", () => coverInput.click());
    coverInput.addEventListener("change", async () => {
      const file = coverInput.files && coverInput.files[0];
      if (!file) return;

      const extension = file.name.slice(file.name.lastIndexOf(".")).toLowerCase();
      const typeOk = file.type === "image/png" || file.type === "image/jpeg" ||
        (!file.type && [".png", ".jpg", ".jpeg"].includes(extension));
      if (!typeOk) {
        UI.toast(T("Profile.CoverType"), "error");
        coverInput.value = "";
        return;
      }
      if (file.size <= 0 || file.size > 2 * 1024 * 1024) {
        UI.toast(T("Profile.CoverSize"), "error");
        coverInput.value = "";
        return;
      }

      const formData = new FormData();
      formData.append("file", file, file.name);

      UI.setLoading(changeCoverButton, true, T("Library.Uploading"));
      try {
        profile = await Api.upload("/profile/cover", formData);
        coverVersion = Date.now();
        renderBanner();
        UI.toast(T("Profile.CoverUpdated"), "success");
      } catch (error) {
        UI.toast(error.message, "error");
      } finally {
        UI.setLoading(changeCoverButton, false);
        coverInput.value = "";
      }
    });
  }

  changePictureButton.addEventListener("click", () => pictureInput.click());

  pictureInput.addEventListener("change", async () => {
    const file = pictureInput.files && pictureInput.files[0];
    if (!file) return;

    const extension = file.name.slice(file.name.lastIndexOf(".")).toLowerCase();
    const typeOk = file.type === "image/png" || file.type === "image/jpeg" ||
      (!file.type && [".png", ".jpg", ".jpeg"].includes(extension));
    if (!typeOk) {
      UI.toast(T("Profile.AvatarType"), "error");
      pictureInput.value = "";
      return;
    }
    if (file.size <= 0 || file.size > 2 * 1024 * 1024) {
      UI.toast(T("Profile.AvatarSize"), "error");
      pictureInput.value = "";
      return;
    }

    const formData = new FormData();
    formData.append("file", file, file.name);

    UI.setLoading(changePictureButton, true, T("Library.Uploading"));
    try {
      profile = await Api.upload("/profile/picture", formData);
      avatarVersion = Date.now();
      UI.invalidateAvatarCache();
      renderAvatar();
      setStoredUser(profile);
      if (window.App && App.refreshUser) App.refreshUser();
      UI.toast(T("Profile.AvatarUpdated"), "success");
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      UI.setLoading(changePictureButton, false);
      pictureInput.value = "";
    }
  });

  passwordForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    UI.clearFieldErrors(passwordForm);

    if (!currentPassword.value) {
      UI.showFieldError(currentPassword, T("Profile.EnterCurrent"));
      currentPassword.focus();
      return;
    }
    if (newPassword.value.length < 8 || newPassword.value.length > 128 ||
      !/[A-Za-z]/.test(newPassword.value) || !/[0-9]/.test(newPassword.value)) {
      UI.showFieldError(newPassword, T("Profile.PasswordRule"));
      newPassword.focus();
      return;
    }
    if (newPassword.value !== confirmPassword.value) {
      UI.showFieldError(confirmPassword, T("Profile.PasswordMismatch"));
      confirmPassword.focus();
      return;
    }

    UI.setLoading(changePasswordButton, true, T("Profile.Updating"));
    try {
      const response = await Api.post("/auth/change-password", {
        currentPassword: currentPassword.value,
        newPassword: newPassword.value
      });
      passwordForm.reset();
      UI.toast((response && response.message) || T("Profile.PasswordChanged"), "success");
    } catch (error) {
      const field = error.details && error.details.field;
      if (field === "currentPassword") UI.showFieldError(currentPassword, error.message);
      else if (field === "password" || field === "newPassword") UI.showFieldError(newPassword, error.message);
      else UI.toast(error.message, "error");
    } finally {
      UI.setLoading(changePasswordButton, false);
    }
  });

  deleteButton.addEventListener("click", () => {
    const password = UI.el("input", { class: "input", type: "password", autocomplete: "current-password" });
    const confirmation = UI.el("input", {
      class: "input",
      type: "text",
      autocomplete: "off",
      placeholder: "DELETE",
      spellcheck: "false"
    });
    const warning = UI.el("div", { class: "alert alert-error", role: "alert" }, [
      UI.el("strong", { text: T("Profile.Permanent") }),
      document.createTextNode(T("Profile.DeleteHint"))
    ]);
    const deleteForm = UI.el("form", null, [
      warning,
      UI.el("div", { class: "mt-4" }, [
        UI.field("Password", password),
        UI.field(T("Profile.TypeDelete"), confirmation)
      ])
    ]);

    UI.modal({
      title: T("Profile.DeleteTitle"),
      body: deleteForm,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: T("Profile.DeleteAction"),
          className: "btn-danger",
          onClick: async ({ button, close }) => {
            UI.clearFieldErrors(deleteForm);
            if (!password.value) {
              UI.showFieldError(password, T("Profile.EnterPassword"));
              return false;
            }
            if (confirmation.value.trim() !== "DELETE") {
              UI.showFieldError(confirmation, T("Profile.DeleteMismatch"));
              return false;
            }

            UI.setLoading(button, true, T("Profile.Deleting"));
            try {
              await Api.del("/profile", { body: { password: password.value } });
              Api.clearSession();
              close();
              location.href = "/login?deleted=1";
              return false;
            } catch (error) {
              const field = error.details && error.details.field;
              if (field === "password") UI.showFieldError(password, error.message);
              else UI.toast(error.message, "error");
              UI.setLoading(button, false);
              return false;
            }
          }
        }
      ]
    });
  });

  logoutButton.addEventListener("click", () => {
    if (window.App && App.logoutUser) App.logoutUser();
  });

  loadProfile();
})();
