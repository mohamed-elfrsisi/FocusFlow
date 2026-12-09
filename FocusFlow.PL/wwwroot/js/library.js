/* Library: upload with drag and drop, rename, download, delete. */
(function () {
  "use strict";

  const MAX_BYTES = 20 * 1024 * 1024;
  const ALLOWED_EXTENSIONS = ["pdf", "docx", "pptx", "xlsx", "txt", "png", "jpg", "jpeg"];
  const ALLOWED_LABEL = "PDF, DOCX, PPTX, XLSX, TXT, PNG, JPG or JPEG";
  const grid = document.getElementById("library-grid");
  const loading = document.getElementById("library-loading");
  const errorBox = document.getElementById("library-error");
  const summary = document.getElementById("library-summary");
  const addButton = document.getElementById("add-item");
  const aiButton = document.getElementById("ai-library-summary");
  const aiOut = document.getElementById("ai-library-summary-out");

  let items = [];

  function extensionOf(name) {
    const index = String(name || "").lastIndexOf(".");
    return index >= 0 ? String(name).slice(index + 1).toLowerCase() : "";
  }

  function withoutExtension(name) {
    const value = String(name || "");
    const index = value.lastIndexOf(".");
    return index > 0 ? value.slice(0, index) : value;
  }

  function downloadName(item) {
    const suffix = "." + item.fileType;
    return item.name.toLowerCase().endsWith(suffix.toLowerCase()) ? item.name : item.name + suffix;
  }

  function fileIcon(type) {
    const label = type === "jpeg" ? "jpg" : type;
    return UI.el("div", { class: "file-icon " + type, "aria-hidden": "true", text: label });
  }

  function render() {
    UI.clear(grid);
    const totalBytes = items.reduce((sum, item) => sum + (Number(item.fileSize) || 0), 0);
    summary.textContent = items.length
      ? items.length + (items.length === 1 ? " item" : " items") + " · " + UI.formatBytes(totalBytes) + " stored"
      : "Your library is empty.";

    if (!items.length) {
      grid.hidden = false;
      const empty = UI.emptyState("▤", "Your library is empty", "Upload notes, slides or references and they will be waiting here.", {
        label: "Add item",
        onClick: openAddDialog
      });
      empty.style.gridColumn = "1 / -1";
      grid.appendChild(empty);
      return;
    }

    grid.hidden = false;
    items.forEach((item) => {
      const download = UI.el("button", { class: "btn btn-sm", type: "button", text: "Download" });
      download.addEventListener("click", () => downloadItem(item, download));
      const rename = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "Rename" });
      rename.addEventListener("click", () => renameItem(item));
      const remove = UI.el("button", { class: "btn btn-ghost btn-sm danger", type: "button", text: "Delete" });
      remove.addEventListener("click", () => deleteItem(item));

      grid.appendChild(UI.el("article", { class: "library-item" }, [
        UI.el("div", { class: "library-item-top" }, [
          fileIcon(item.fileType),
          UI.el("div", null, [
            UI.el("div", { class: "library-name", text: item.name }),
            UI.el("div", { class: "library-meta", text: UI.formatBytes(item.fileSize) + " · " + UI.formatDate(item.uploadedAt) })
          ])
        ]),
        UI.el("div", { class: "library-actions" }, [download, rename, remove])
      ]));
    });
  }

  async function downloadItem(item, button) {
    UI.setLoading(button, true, "…");
    try {
      const blob = await Api.fetchBlob(item.downloadUrl.replace(/^\/api/, ""));
      const url = URL.createObjectURL(blob);
      const link = UI.el("a", { href: url, download: downloadName(item) });
      document.body.appendChild(link);
      link.click();
      link.remove();
      window.setTimeout(() => URL.revokeObjectURL(url), 4000);
    } catch (error) {
      UI.toast(error.message, "error");
    } finally {
      UI.setLoading(button, false);
    }
  }

  function renameItem(item) {
    const input = UI.el("input", { class: "input", type: "text", value: item.name, maxlength: "150" });
    UI.modal({
      title: "Rename item",
      body: UI.el("form", null, [UI.field("Item name", input)]),
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Save name",
          className: "btn-primary",
          onClick: async ({ button }) => {
            const name = input.value.trim();
            if (!name) {
              UI.showFieldError(input, "Enter an item name.");
              return false;
            }
            UI.setLoading(button, true, "Saving…");
            try {
              const updated = await Api.put("/library/" + item.itemId, { name });
              Object.assign(item, updated);
              render();
              UI.toast("Item renamed.", "success");
            } catch (error) {
              UI.toast(error.message, "error");
              UI.setLoading(button, false);
              return false;
            }
          }
        }
      ]
    });
  }

  async function deleteItem(item) {
    const ok = await UI.confirmDialog({
      title: "Delete this item?",
      message: "“" + item.name + "” will be removed from your library. This cannot be undone.",
      confirmLabel: "Delete item"
    });
    if (!ok) return;
    try {
      await Api.del("/library/" + item.itemId);
      items = items.filter((entry) => entry.itemId !== item.itemId);
      render();
      UI.toast("Item deleted.", "success");
    } catch (error) {
      UI.toast(error.message, "error");
    }
  }

  function openAddDialog() {
    const nameInput = UI.el("input", {
      class: "input",
      type: "text",
      maxlength: "150",
      placeholder: "e.g. Week 4 lecture notes",
      autocomplete: "off"
    });
    const fileInput = UI.el("input", {
      type: "file",
      accept: ".pdf,.docx,.pptx,.xlsx,.txt,.png,.jpg,.jpeg",
      hidden: true,
      "aria-hidden": "true",
      tabindex: "-1"
    });
    const fileName = UI.el("div", { class: "drop-file" });
    const progressBar = UI.el("div", { class: "progress-bar", style: "width:0" });
    const progressText = UI.el("div", { class: "upload-progress-text", text: "Preparing upload…" });
    const progressWrap = UI.el("div", { class: "upload-progress", hidden: true }, [
      UI.el("div", { class: "progress", role: "progressbar", "aria-label": "Upload progress", "aria-valuemin": "0", "aria-valuemax": "100", "aria-valuenow": "0" }, [progressBar]),
      progressText
    ]);
    const zone = UI.el("div", {
      class: "drop-zone",
      role: "button",
      tabindex: "0",
      "aria-label": "Choose a file or drop it here"
    }, [
      UI.el("div", { class: "drop-zone-icon", "aria-hidden": "true", text: "⇪" }),
      UI.el("div", { class: "drop-zone-text" }, [
        UI.el("b", { text: "Click to choose a file" }),
        document.createTextNode(" or drag and drop it here")
      ]),
      UI.el("div", { class: "small muted mt-2", text: ALLOWED_LABEL + " · up to 20 MB" }),
      fileName
    ]);

    let selectedFile = null;

    function setFile(file) {
      if (!file) return;
      const extension = extensionOf(file.name);
      if (!ALLOWED_EXTENSIONS.includes(extension)) {
        UI.toast("That file type is not supported. Use " + ALLOWED_LABEL + ".", "error");
        fileInput.value = "";
        return;
      }
      if (file.size <= 0 || file.size > MAX_BYTES) {
        UI.toast("The file must be larger than 0 bytes and no more than 20 MB.", "error");
        fileInput.value = "";
        return;
      }
      selectedFile = file;
      fileName.textContent = file.name + " · " + UI.formatBytes(file.size);
      zone.classList.remove("invalid");
      const error = zone.parentElement && zone.parentElement.querySelector(".field-error");
      if (error) error.remove();
      if (!nameInput.value.trim()) nameInput.value = withoutExtension(file.name);
    }

    zone.addEventListener("click", () => fileInput.click());
    zone.addEventListener("keydown", (event) => {
      if (event.key === "Enter" || event.key === " ") {
        event.preventDefault();
        fileInput.click();
      }
    });
    ["dragenter", "dragover"].forEach((type) => {
      zone.addEventListener(type, (event) => {
        event.preventDefault();
        zone.classList.add("dragover");
      });
    });
    ["dragleave", "dragend"].forEach((type) => {
      zone.addEventListener(type, () => zone.classList.remove("dragover"));
    });
    zone.addEventListener("drop", (event) => {
      event.preventDefault();
      zone.classList.remove("dragover");
      const file = event.dataTransfer && event.dataTransfer.files && event.dataTransfer.files[0];
      if (file) {
        try {
          fileInput.files = event.dataTransfer.files;
        } catch {
          /* browsers that do not allow assigning files still get the selected file below */
        }
        setFile(file);
      }
    });
    fileInput.addEventListener("change", () => setFile(fileInput.files && fileInput.files[0]));

    const form = UI.el("form", null, [
      UI.field("Item name", nameInput, "Optional — we can use the file name."),
      UI.el("div", { class: "field" }, [
        UI.el("label", { text: "File" }),
        zone,
        fileInput,
        progressWrap
      ])
    ]);

    UI.modal({
      title: "Add to library",
      body: form,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Upload item",
          className: "btn-primary",
          onClick: async ({ button, close }) => {
            if (!selectedFile) {
              UI.showFieldError(zone, "Choose a file to upload.");
              return false;
            }
            const name = nameInput.value.trim() || withoutExtension(selectedFile.name);
            if (name.length > 150) {
              UI.showFieldError(nameInput, "Use 150 characters or fewer.");
              return false;
            }

            const formData = new FormData();
            formData.append("name", name);
            formData.append("file", selectedFile, selectedFile.name);

            UI.setLoading(button, true, "Uploading…");
            progressWrap.hidden = false;
            progressBar.style.width = "0";
            progressText.textContent = "Uploading… 0%";

            try {
              const created = await Api.upload("/library", formData, (percent) => {
                progressBar.style.width = percent + "%";
                const bar = progressBar.parentElement;
                if (bar) bar.setAttribute("aria-valuenow", String(percent));
                progressText.textContent = percent < 100 ? "Uploading… " + percent + "%" : "Finishing up…";
              });
              items.unshift(created);
              render();
              close();
              UI.toast("Added to your library.", "success");
              return false;
            } catch (error) {
              progressWrap.hidden = true;
              UI.toast(error.message, "error");
              UI.setLoading(button, false);
              return false;
            }
          }
        }
      ]
    });
  }

  async function summarizeLibrary() {
    if (!aiButton || !aiOut) return;
    UI.setLoading(aiButton, true, "Reading…");
    UI.clear(aiOut);
    aiOut.appendChild(UI.loadingBlock("Reading your library…"));
    try {
      const result = await Api.post("/ai/library/summarize", {
        items: items.map((item) => ({
          name: item.name,
          fileType: item.fileType,
          fileSize: item.fileSize,
          uploadedAt: item.uploadedAt
        }))
      });
      UI.clear(aiOut);
      aiOut.appendChild(UI.el("div", { class: "ai-report" }, [
        UI.el("span", { class: "ai-report-label", text: "Your library report" }),
        UI.el("p", { text: result.text })
      ]));
    } catch (error) {
      UI.clear(aiOut);
      aiOut.textContent = error.message;
    } finally {
      UI.setLoading(aiButton, false);
    }
  }

  async function load() {
    loading.hidden = false;
    errorBox.hidden = true;
    grid.hidden = true;
    summary.textContent = "Loading your library…";
    try {
      items = await Api.get("/library");
      items.sort((a, b) => new Date(b.uploadedAt) - new Date(a.uploadedAt) || b.itemId - a.itemId);
      loading.hidden = true;
      render();
    } catch (error) {
      loading.hidden = true;
      grid.hidden = true;
      errorBox.hidden = false;
      UI.clear(errorBox);
      errorBox.appendChild(UI.errorBlock(error.message, load));
      summary.textContent = "Your library could not be loaded.";
    }
  }

  addButton.addEventListener("click", openAddDialog);
  if (aiButton) aiButton.addEventListener("click", summarizeLibrary);
  load();
})();
