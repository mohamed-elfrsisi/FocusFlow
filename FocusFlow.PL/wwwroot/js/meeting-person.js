/* Meeting person page: profile + camera (self) + session tasks for one participant. */
(function () {
  "use strict";

  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }

  const sessionId = Number(UI.getParam("sessionId"));
  const userId = UI.getParam("userId") || "";
  const loading = document.getElementById("mp-loading");
  const errorBox = document.getElementById("mp-error");
  const content = document.getElementById("mp-content");
  const back = document.getElementById("mp-back");
  const avatarHost = document.getElementById("mp-avatar");
  const nameEl = document.getElementById("mp-name");
  const metaEl = document.getElementById("mp-meta");
  const tasksEl = document.getElementById("mp-tasks");
  const taskCount = document.getElementById("mp-task-count");
  const video = document.getElementById("mp-video");
  const cameraState = document.getElementById("mp-camera-state");
  const cameraEmpty = document.getElementById("mp-camera-empty");
  const cameraActions = document.getElementById("mp-camera-actions");
  const cameraToggle = document.getElementById("mp-camera-toggle");

  let stream = null;

  function isYou() {
    const me = Api.getUser() || {};
    return String(me.userId) === String(userId);
  }

  function setCameraUi(on) {
    cameraState.textContent = on ? T("SR.CameraOn") : T("SR.CameraOff");
    cameraState.className = "badge " + (on ? "badge-success" : "");
    cameraToggle.textContent = on ? T("SR.CloseCamera") : T("SR.OpenCamera");
    video.hidden = !on;
    cameraEmpty.hidden = on;
  }

  async function stopCamera() {
    if (stream) {
      stream.getTracks().forEach((t) => t.stop());
      stream = null;
    }
    video.srcObject = null;
    setCameraUi(false);
  }

  async function startCamera() {
    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
      UI.toast(T("SR.NoCamera"), "error");
      return;
    }
    try {
      stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: "user" }, audio: false });
      video.srcObject = stream;
      setCameraUi(true);
    } catch {
      UI.toast(T("SR.NoCamera"), "error");
      setCameraUi(false);
    }
  }

  function renderTasks(participant) {
    UI.clear(tasksEl);
    const tasks = (participant.tasks || []).slice();
    taskCount.textContent = String(tasks.length);
    if (!tasks.length) {
      tasksEl.appendChild(UI.el("p", { class: "small muted", text: isYou() ? T("SR.BoxEmpty") : T("SR.NoTasks") }));
      return;
    }
    const groups = UI.groupSessionTasks(tasks);
    ["High", "Medium", "Low"].forEach((priority) => {
      const items = groups[priority];
      if (!items.length) return;
      tasksEl.appendChild(UI.el("div", { class: "mini-priority " + priority.toLowerCase(), text: T("Common.Priority." + priority) + " (" + items.length + ")" }));
      items.forEach((task) => {
        tasksEl.appendChild(UI.el("div", { class: "mini-task" + (task.isChecked ? " done" : "") }, [
          UI.el("input", { type: "checkbox", checked: task.isChecked, disabled: true }),
          UI.el("span", { text: task.title })
        ]));
      });
    });
  }

  async function load() {
    if (!sessionId || Number.isNaN(sessionId) || !userId) {
      loading.hidden = true;
      errorBox.hidden = false;
      errorBox.appendChild(UI.errorBlock(T("SR.LinkIncomplete"), () => location.href = "/teams"));
      return;
    }
    try {
      const session = await Api.get("/sessions/" + sessionId);
      const participant = (session.participants || []).find((p) => String(p.userId) === String(userId));
      if (!participant) throw new Error(T("Common.NotFound", "Not found."));

      loading.hidden = true;
      content.hidden = false;
      document.title = participant.name + " — Focus Flow";
      back.href = "/session-room?sessionId=" + sessionId;
      back.textContent = T("SR.BackToTeam");
      UI.clear(avatarHost);
      avatarHost.appendChild(UI.avatarElement({ userId: participant.userId, name: participant.name, avatarUrl: participant.avatarUrl }, "avatar-xl"));
      nameEl.textContent = participant.name + (isYou() ? " (" + T("SR.You") + ")" : "");
      UI.clear(metaEl);
      metaEl.appendChild(UI.el("span", { class: "chip", text: session.teamName || T("SR.Team") }));
      metaEl.appendChild(UI.el("span", { class: "chip", text: participant.isHost ? T("SR.HostBadge") : T("Teams.Member") }));
      metaEl.appendChild(UI.el("span", { class: "chip", text: participant.leftAt ? T("SR.HeroEnded") : T("SR.HeroLive") }));

      renderTasks(participant);

      if (isYou()) {
        cameraActions.hidden = false;
        setCameraUi(false);
        cameraToggle.addEventListener("click", () => {
          if (stream) stopCamera();
          else startCamera();
        });
        window.addEventListener("beforeunload", stopCamera);
      } else {
        cameraActions.hidden = true;
        setCameraUi(false);
        cameraEmpty.innerHTML = "";
        cameraEmpty.appendChild(UI.el("p", { class: "muted small", text: T("SR.CameraOff") }));
      }
    } catch (error) {
      loading.hidden = true;
      errorBox.hidden = false;
      UI.clear(errorBox);
      errorBox.appendChild(UI.errorBlock(error.message, load));
    }
  }

  load();
})();
