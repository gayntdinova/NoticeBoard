import { config } from "./config.js";

const $ = (selector, root = document) => root.querySelector(selector);
const categories = [
  { id: 1, name: "Электроника", icon: "electronics", color: "#e8ede8", ink: "#819b89", enumName: "Electronics" },
  { id: 2, name: "Одежда", icon: "clothing", color: "#f0e9e3", ink: "#b19681", enumName: "Clothing" },
  { id: 3, name: "Дом", icon: "home", color: "#ecebdc", ink: "#9b9f70", enumName: "Home" },
  { id: 4, name: "Транспорт", icon: "transport", color: "#e4ecee", ink: "#8aa3ad", enumName: "Transport" },
  { id: 5, name: "Услуги", icon: "services", color: "#ece8ef", ink: "#a193ae", enumName: "Services" },
  { id: 0, name: "Другое", icon: "grid", color: "#edf0e3", ink: "#94a17a", enumName: "Other" }
];
const apiBase = config.apiBaseUrl.replace(/\/+$/, "");
const storageKey = "noticeboard:edit-keys:" + (apiBase || location.origin);
const state = { category: "", page: 1, pageSize: 12, totalCount: 0, editingId: null, details: null, deleteId: null };
const money = new Intl.NumberFormat("ru-RU", { style: "currency", currency: "RUB", maximumFractionDigits: 2 });
const shortDate = new Intl.DateTimeFormat("ru-RU", { day: "numeric", month: "short" });
const fullDate = new Intl.DateTimeFormat("ru-RU", { day: "numeric", month: "long", year: "numeric" });
let listRequest = 0;
let infoRequest = 0;
let detailRequest = 0;
let toastTimer;
let emptyAction = openCreate;
let savedKeys = readKeys();

function readKeys() {
  try {
    const value = JSON.parse(localStorage.getItem(storageKey) || "{}");
    return value && typeof value === "object" && !Array.isArray(value) ? value : {};
  } catch {
    return {};
  }
}

function getKey(id) {
  return typeof savedKeys[id] === "string" ? savedKeys[id] : "";
}

function saveKey(id, key) {
  savedKeys[id] = key;
  try {
    localStorage.setItem(storageKey, JSON.stringify(savedKeys));
    return true;
  } catch {
    return false;
  }
}

function removeKey(id) {
  delete savedKeys[id];
  try {
    localStorage.setItem(storageKey, JSON.stringify(savedKeys));
  } catch {
    return;
  }
}

function showToast(message) {
  clearTimeout(toastTimer);
  $("#toast").textContent = message;
  $("#toast").hidden = false;
  toastTimer = setTimeout(() => { $("#toast").hidden = true; }, 4500);
}

function showError(selector, message = "") {
  const element = $(selector);
  element.textContent = message;
  element.hidden = !message;
}

async function request(path, { method = "GET", body, editKey } = {}) {
  if (editKey !== undefined && !/^[0-9a-f]{64}$/i.test(editKey)) {
    throw new Error("Неверный ключ редактирования.");
  }
  const headers = { Accept: "application/json" };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  if (editKey !== undefined) headers["X-Edit-Key"] = editKey;
  let response;
  try {
    response = await fetch(apiBase + path, {
      method,
      headers,
      cache: "no-store",
      body: body === undefined ? undefined : JSON.stringify(body)
    });
  } catch {
    throw new Error("Не удалось связаться с сервером. Проверьте подключение и попробуйте ещё раз.");
  }

  if (response.status === 204) return null;
  const fallbackMessage = response.status === 403 && editKey !== undefined
    ? "Неверный ключ редактирования."
    : response.status === 404 ? "Объявление не найдено." : "Не удалось выполнить запрос. Попробуйте позже.";
  let data;
  try {
    data = await response.json();
  } catch {
    throw new Error(response.ok ? "Сервер вернул неожиданный ответ." : fallbackMessage);
  }

  if (!response.ok) {
    const validationErrors = data?.errors && Object.values(data.errors).flat();
    const message = validationErrors?.length
      ? [...new Set(validationErrors)].join(" ")
      : data?.detail || data?.error || fallbackMessage;
    throw new Error(message);
  }
  return data;
}

function categoryFor(value) {
  return categories.find(category => category.id === Number(value) || category.enumName === value) || categories.at(-1);
}

function priceLabel(value) {
  return Number(value) === 0 ? "Бесплатно" : money.format(value);
}

function dateLabel(value, format = shortDate) {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? "" : format.format(date);
}

function hasFilters() {
  return state.category !== "" || Boolean($("#search").value.trim() || $("#min-price").value || $("#max-price").value);
}

function syncCategories() {
  for (const button of $("#categories").children) {
    button.setAttribute("aria-pressed", String(button.dataset.category === state.category));
  }
}

function renderCategories() {
  for (const category of [{ id: "", name: "Все объявления", icon: "grid" }, ...categories]) {
    const button = document.createElement("button");
    button.type = "button";
    button.className = "category-button";
    button.dataset.category = String(category.id);
    const icon = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    icon.setAttribute("aria-hidden", "true");
    const use = document.createElementNS("http://www.w3.org/2000/svg", "use");
    use.setAttribute("href", "#icon-" + category.icon);
    icon.append(use);
    button.append(icon, document.createTextNode(category.name));
    button.addEventListener("click", () => {
      if (!validateFilters()) return;
      state.category = String(category.id);
      state.page = 1;
      syncCategories();
      void loadListings();
    });
    $("#categories").append(button);
  }

  const placeholder = new Option("Выберите категорию", "", true, true);
  placeholder.disabled = true;
  $("#editor-category").append(placeholder);
  for (const category of categories) {
    $("#editor-category").append(new Option(category.name, String(category.id)));
  }
  syncCategories();
}

function validateFilters() {
  const form = $("#filters");
  showError("#filter-error");
  if (!form.reportValidity()) return false;
  const min = $("#min-price").value;
  const max = $("#max-price").value;
  if ((min !== "" && !Number.isFinite(Number(min))) || (max !== "" && !Number.isFinite(Number(max)))) {
    showError("#filter-error", "Укажите корректные границы цены.");
    return false;
  }
  if (min !== "" && max !== "" && Number(min) > Number(max)) {
    showError("#filter-error", "Минимальная цена не должна превышать максимальную.");
    return false;
  }
  return true;
}

function resetFilters() {
  $("#filters").reset();
  state.category = "";
  state.page = 1;
  syncCategories();
  showError("#filter-error");
}

function renderSkeletons() {
  $("#cards").replaceChildren();
  for (let index = 0; index < 6; index++) {
    const skeleton = document.createElement("div");
    skeleton.className = "card skeleton";
    skeleton.setAttribute("aria-hidden", "true");
    $("#cards").append(skeleton);
  }
}

function renderCard(advertisement) {
  const card = $("#card-template").content.firstElementChild.cloneNode(true);
  const category = categoryFor(advertisement.category);
  card.style.setProperty("--tile", category.color);
  card.style.setProperty("--tile-ink", category.ink);
  $(".category-label", card).textContent = category.name;
  $(".category-illustration use", card).setAttribute("href", "#icon-" + category.icon);
  $(".card-category", card).textContent = category.name;
  $("h3", card).textContent = advertisement.title;
  $(".card-description", card).textContent = advertisement.description;
  $(".card-price", card).textContent = priceLabel(advertisement.price);
  $(".card-author", card).textContent = advertisement.authorName;
  $("time", card).textContent = dateLabel(advertisement.createdAt);
  $("time", card).dateTime = advertisement.createdAt;
  $(".owned-badge", card).hidden = !getKey(advertisement.id);
  $(".card-open", card).addEventListener("click", () => { void openDetails(advertisement.id); });
  return card;
}

function showEmpty(title, description, buttonText, action) {
  $("#empty-title").textContent = title;
  $("#empty-description").textContent = description;
  $("#empty-action").textContent = buttonText;
  $("#empty-state").hidden = false;
  emptyAction = action;
}

async function refreshBackendInfo() {
  const currentRequest = ++infoRequest;
  try {
    const info = await request("/api/system/info");
    if (currentRequest !== infoRequest) return;
    $("#backend-version").textContent = info.backendVersion;
    $("#replica-id").textContent = info.replicaId;
  } catch {
    if (currentRequest !== infoRequest) return;
    $("#backend-version").textContent = "—";
    $("#replica-id").textContent = "—";
  }
}

async function loadListings() {
  const currentRequest = ++listRequest;
  const params = new URLSearchParams({ page: String(state.page), pageSize: String(state.pageSize) });
  const search = $("#search").value.trim();
  if (search) params.set("search", search);
  if (state.category !== "") params.set("category", state.category);
  if ($("#min-price").value !== "") params.set("minPrice", $("#min-price").value);
  if ($("#max-price").value !== "") params.set("maxPrice", $("#max-price").value);
  $("#cards").setAttribute("aria-busy", "true");
  $("#list-status").textContent = "Ищем хорошие находки…";
  $("#empty-state").hidden = true;
  $("#pagination").hidden = true;
  $("#reset-filters").hidden = !hasFilters();
  $("#result-count").textContent = "";
  renderSkeletons();
  void refreshBackendInfo();

  try {
    const response = await request("/api/advertisements?" + params);
    if (currentRequest !== listRequest) return;
    if (!Array.isArray(response.items) || !Number.isFinite(response.totalCount)) {
      throw new Error("Не удалось прочитать список объявлений.");
    }
    state.totalCount = response.totalCount;
    const pages = Math.max(1, Math.ceil(state.totalCount / state.pageSize));
    if (state.page > pages) {
      state.page = pages;
      void loadListings();
      return;
    }
    $("#cards").replaceChildren(...response.items.map(renderCard));
    $("#result-count").textContent = String(state.totalCount);
    $("#list-status").textContent = "";
    if (!response.items.length) {
      if (hasFilters()) {
        showEmpty("Пока ничего не нашлось", "Попробуйте другой запрос, категорию или диапазон цены.", "Сбросить фильтры", () => {
          resetFilters();
          void loadListings();
        });
      } else {
        showEmpty("Здесь начинается что-то хорошее", "Пока объявлений нет. Разместите первое — возможно, кто-то ищет именно это.", "Подать объявление", openCreate);
      }
    }
    $("#pagination").hidden = pages <= 1;
    $("#page-label").textContent = state.page + " из " + pages;
    $("#previous-page").disabled = state.page <= 1;
    $("#next-page").disabled = state.page >= pages;
  } catch (error) {
    if (currentRequest !== listRequest) return;
    $("#cards").replaceChildren();
    $("#list-status").textContent = "";
    showEmpty("Не удалось загрузить объявления", error.message, "Попробовать снова", () => { void loadListings(); });
  } finally {
    if (currentRequest === listRequest) $("#cards").setAttribute("aria-busy", "false");
  }
}

function openCreate() {
  state.editingId = null;
  const form = $("#editor-form");
  form.reset();
  $("#editor-heading").textContent = "Новое объявление";
  $("#editor-submit").firstChild.textContent = "Опубликовать";
  $("#editor-key-field").hidden = true;
  form.elements.editKey.required = false;
  showError("#editor-error");
  $("#editor-dialog").showModal();
}

function openEdit() {
  const advertisement = state.details;
  if (!advertisement) return;
  $("#details-actions").open = false;
  state.editingId = advertisement.id;
  const form = $("#editor-form");
  form.reset();
  for (const field of ["title", "description", "price", "authorName", "contactInfo"]) {
    form.elements[field].value = advertisement[field];
  }
  form.elements.category.value = String(categoryFor(advertisement.category).id);
  form.elements.editKey.value = getKey(advertisement.id);
  form.elements.editKey.required = true;
  $("#editor-key-field").hidden = false;
  $("#editor-heading").textContent = "Редактировать объявление";
  $("#editor-submit").firstChild.textContent = "Сохранить";
  showError("#editor-error");
  $("#details-dialog").close();
  $("#editor-dialog").showModal();
}

async function openDetails(id) {
  const currentRequest = ++detailRequest;
  state.details = null;
  $("#details-title").textContent = "Объявление";
  $("#details-category").textContent = "";
  $("#details-category-badge").hidden = true;
  $("#details-actions").open = false;
  $("#details-actions").hidden = true;
  $("#details-content").hidden = true;
  $("#details-loading").hidden = false;
  showError("#details-error");
  $("#details-dialog").showModal();
  try {
    const advertisement = await request("/api/advertisements/" + encodeURIComponent(id));
    if (currentRequest !== detailRequest || !$("#details-dialog").open) return;
    state.details = advertisement;
    const category = categoryFor(advertisement.category);
    $("#details-category").textContent = category.name;
    $("#details-category-icon").setAttribute("href", "#icon-" + category.icon);
    $("#details-category-badge").hidden = false;
    $("#details-title").textContent = advertisement.title;
    $("#details-price").textContent = priceLabel(advertisement.price);
    $("#details-description").textContent = advertisement.description;
    $("#details-author").textContent = advertisement.authorName;
    $("#details-contact").textContent = advertisement.contactInfo;
    $("#details-date").textContent = "Опубликовано " + dateLabel(advertisement.createdAt, fullDate) +
      (advertisement.updatedAt ? " · Изменено " + dateLabel(advertisement.updatedAt, fullDate) : "");
    $("#details-content").hidden = false;
    $("#details-actions").hidden = false;
  } catch (error) {
    if (currentRequest === detailRequest && $("#details-dialog").open) showError("#details-error", error.message);
  } finally {
    if (currentRequest === detailRequest) $("#details-loading").hidden = true;
  }
}

function setBusy(dialog, busy) {
  dialog.dataset.busy = String(busy);
  for (const button of dialog.querySelectorAll("button")) button.disabled = busy;
}

async function submitEditor(event) {
  event.preventDefault();
  const form = event.currentTarget;
  const dialog = $("#editor-dialog");
  if (dialog.dataset.busy === "true") return;
  const data = new FormData(form);
  const payload = {
    title: data.get("title").trim(),
    description: data.get("description").trim(),
    price: Number(data.get("price")),
    category: Number(data.get("category")),
    authorName: data.get("authorName").trim(),
    contactInfo: data.get("contactInfo").trim()
  };
  if (!payload.title || !payload.description || !payload.authorName || !payload.contactInfo) {
    showError("#editor-error", "Заполните заголовок, описание, имя и контакты. Поля не должны состоять из пробелов.");
    return;
  }
  if (!Number.isFinite(payload.price) || payload.price < 0) {
    showError("#editor-error", "Укажите корректную неотрицательную цену.");
    return;
  }
  showError("#editor-error");
  setBusy(dialog, true);
  try {
    if (state.editingId) {
      const editKey = data.get("editKey").trim();
      await request("/api/advertisements/" + encodeURIComponent(state.editingId), { method: "PUT", body: payload, editKey });
      const stored = saveKey(state.editingId, editKey);
      dialog.close();
      showToast(stored ? "Изменения сохранены" : "Изменения сохранены. Сохраните ключ отдельно: хранилище браузера недоступно.");
    } else {
      const response = await request("/api/advertisements", { method: "POST", body: payload });
      const stored = saveKey(response.advertisement.id, response.editKey);
      $("#created-key").value = response.editKey;
      $("#copy-key").textContent = "Скопировать ключ";
      $("#key-storage-note").textContent = stored
        ? "Ключ сохранён в этом браузере. Сделайте копию: при очистке данных браузера он потеряется."
        : "Браузер не разрешил сохранить ключ. Обязательно скопируйте его сейчас.";
      dialog.close();
      $("#success-dialog").showModal();
      resetFilters();
    }
    void loadListings();
  } catch (error) {
    showError("#editor-error", error.message);
  } finally {
    setBusy(dialog, false);
  }
}

function openDelete() {
  if (!state.details) return;
  $("#details-actions").open = false;
  state.deleteId = state.details.id;
  $("#delete-description").textContent = "«" + state.details.title + "» будет удалено без возможности восстановления.";
  $("#delete-form").reset();
  $("#delete-form").elements.editKey.value = getKey(state.deleteId);
  showError("#delete-error");
  $("#details-dialog").close();
  $("#delete-dialog").showModal();
}

async function submitDelete(event) {
  event.preventDefault();
  const dialog = $("#delete-dialog");
  if (dialog.dataset.busy === "true" || !state.deleteId) return;
  const editKey = new FormData(event.currentTarget).get("editKey").trim();
  showError("#delete-error");
  setBusy(dialog, true);
  try {
    await request("/api/advertisements/" + encodeURIComponent(state.deleteId), { method: "DELETE", editKey });
    removeKey(state.deleteId);
    dialog.close();
    showToast("Объявление удалено");
    void loadListings();
  } catch (error) {
    showError("#delete-error", error.message);
  } finally {
    setBusy(dialog, false);
  }
}

for (const dialog of document.querySelectorAll("dialog")) {
  for (const button of dialog.querySelectorAll("[data-close]")) {
    button.addEventListener("click", () => {
      if (dialog.dataset.busy !== "true") dialog.close();
    });
  }
  dialog.addEventListener("cancel", event => {
    if (dialog.dataset.busy === "true") event.preventDefault();
  });
  dialog.addEventListener("click", event => {
    if (event.target !== dialog || dialog.dataset.busy === "true") return;
    const rect = dialog.getBoundingClientRect();
    if (event.clientX < rect.left || event.clientX > rect.right || event.clientY < rect.top || event.clientY > rect.bottom) dialog.close();
  });
}

$("#filters").addEventListener("submit", event => {
  event.preventDefault();
  if (!validateFilters()) return;
  state.page = 1;
  void loadListings();
});
$("#reset-filters").addEventListener("click", () => { resetFilters(); void loadListings(); });
$("#refresh-button").addEventListener("click", () => { if (validateFilters()) void loadListings(); });
$("#empty-action").addEventListener("click", () => emptyAction());
$("#previous-page").addEventListener("click", () => {
  if (state.page <= 1 || !validateFilters()) return;
  state.page--;
  void loadListings();
  $("#listings").scrollIntoView({ block: "start" });
});
$("#next-page").addEventListener("click", () => {
  if (state.page * state.pageSize >= state.totalCount || !validateFilters()) return;
  state.page++;
  void loadListings();
  $("#listings").scrollIntoView({ block: "start" });
});
for (const id of ["#create-button", "#invite-button"]) $(id).addEventListener("click", openCreate);
$("#help-button").addEventListener("click", () => $("#help-dialog").showModal());
$("#editor-form").addEventListener("submit", event => { void submitEditor(event); });
$("#details-edit").addEventListener("click", openEdit);
$("#details-delete").addEventListener("click", openDelete);
document.addEventListener("pointerdown", event => {
  if (!$("#details-actions").contains(event.target)) $("#details-actions").open = false;
});
$("#details-dialog").addEventListener("cancel", event => {
  if ($("#details-actions").open) {
    event.preventDefault();
    $("#details-actions").open = false;
    $("#details-actions summary").focus();
  }
});
$("#details-dialog").addEventListener("close", () => { $("#details-actions").open = false; });
$("#delete-form").addEventListener("submit", event => { void submitDelete(event); });
$("#copy-key").addEventListener("click", async () => {
  try {
    await navigator.clipboard.writeText($("#created-key").value);
    $("#copy-key").textContent = "Ключ скопирован";
  } catch {
    $("#created-key").focus();
    $("#created-key").select();
    $("#key-storage-note").textContent = "Скопируйте выделенный ключ вручную.";
  }
});
$("#frontend-version").textContent = config.frontendVersion;
renderCategories();
void loadListings();
