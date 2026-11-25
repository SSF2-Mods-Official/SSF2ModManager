const { contextBridge, ipcRenderer } = require("electron");

contextBridge.exposeInMainWorld("reviewApi", {
  loadResults: () => ipcRenderer.invoke("load-results"),
  saveRows: (rows) => ipcRenderer.invoke("save-rows", rows),
  openExternal: (url) => ipcRenderer.invoke("open-external", url),
});
