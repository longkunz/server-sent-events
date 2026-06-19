const startButton = document.querySelector("#start-export");
const simulateFailureCheckbox = document.querySelector("#simulate-failure");
const jobIdValue = document.querySelector("#job-id");
const statusValue = document.querySelector("#status");
const connectionValue = document.querySelector("#connection");
const progressValue = document.querySelector("#progress-value");
const progressBar = document.querySelector("#progress-bar");
const progressTrack = document.querySelector(".progress-track");
const logs = document.querySelector("#logs");
const result = document.querySelector("#result");

let eventSource;

startButton.addEventListener("click", startExport);

async function startExport() {
  resetUi();
  startButton.disabled = true;
  setStatus("Starting");
  setConnection("Connecting");

  try {
    const response = await fetch("/api/reports/export", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        reportType: "monthly-sales",
        fail: simulateFailureCheckbox.checked
      })
    });

    if (!response.ok) {
      throw new Error(`Failed to start export (${response.status})`);
    }

    const job = await response.json();
    jobIdValue.textContent = job.jobId;
    connectToEvents(job.eventsUrl);
  } catch (error) {
    failUi(error instanceof Error ? error.message : "Failed to start export");
  }
}

function connectToEvents(eventsUrl) {
  eventSource = new EventSource(eventsUrl);

  eventSource.addEventListener("connected", ({ data }) => {
    const event = JSON.parse(data);
    setConnection("Connected");
    addLog(event.message);
  });

  eventSource.addEventListener("progress", ({ data }) => {
    const event = JSON.parse(data);
    setStatus("Running");
    setConnection("Streaming");
    setProgress(event.percent);
    addLog(`${event.percent}% - ${event.message}`);
  });

  eventSource.addEventListener("done", ({ data }) => {
    const event = JSON.parse(data);
    setStatus("Completed");
    setConnection("Completed");
    setProgress(100);
    setResultLink(event.downloadUrl);
    addLog(event.message);
    finishStream();
  });

  eventSource.addEventListener("failed", ({ data }) => {
    const event = JSON.parse(data);
    setStatus("Failed");
    setConnection("Failed");
    result.textContent = event.message;
    addLog(event.message);
    finishStream();
  });

  eventSource.onerror = () => {
    failUi("SSE connection error");
    finishStream();
  };
}

function resetUi() {
  eventSource?.close();
  eventSource = undefined;
  jobIdValue.textContent = "-";
  setStatus("Idle");
  setConnection("Disconnected");
  setProgress(0);
  logs.replaceChildren(createLogItem("No logs yet", "empty-log"));
  result.textContent = "-";
}

function setStatus(status) {
  statusValue.textContent = status;
}

function setConnection(status) {
  connectionValue.textContent = status;
}

function setProgress(percent) {
  progressValue.textContent = `${percent}%`;
  progressBar.style.width = `${percent}%`;
  progressTrack.setAttribute("aria-valuenow", String(percent));
}

function addLog(message) {
  logs.querySelector(".empty-log")?.remove();
  const timestamp = new Date().toLocaleTimeString();
  logs.append(createLogItem(`[${timestamp}] ${message}`));
  logs.scrollTop = logs.scrollHeight;
}

function createLogItem(message, className) {
  const item = document.createElement("li");
  item.textContent = message;
  if (className) item.className = className;
  return item;
}

function setResultLink(downloadUrl) {
  const message = document.createTextNode("Report export completed.");
  const link = document.createElement("a");
  link.href = downloadUrl;
  link.textContent = "Download report";
  result.replaceChildren(message, link);
}

function failUi(message) {
  setStatus("Failed");
  setConnection("Error");
  result.textContent = message;
  addLog(message);
  startButton.disabled = false;
}

function finishStream() {
  eventSource?.close();
  eventSource = undefined;
  startButton.disabled = false;
}