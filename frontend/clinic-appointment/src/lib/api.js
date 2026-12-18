export class ApiError extends Error {
  constructor({ status, message, fieldErrors = {} }) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.message = message;
    this.fieldErrors = fieldErrors;
  }
}

let unauthorizedHandler = null;

export function setUnauthorizedHandler(handler) {
  unauthorizedHandler = handler;
}

function toCamelCaseField(key) {
  if (!key) return "";
  const cleaned = key.replace(/^\$\./, "");
  return cleaned
    .split(".")
    .map((segment) =>
      segment ? segment.charAt(0).toLowerCase() + segment.slice(1) : segment
    )
    .join(".");
}

export function buildApiUrl(path, params) {
  const normalizedPath = path.startsWith("/api")
    ? path
    : `/api${path.startsWith("/") ? path : `/${path}`}`;

  if (!params) return normalizedPath;

  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== "") {
      search.set(key, String(value));
    }
  }

  const query = search.toString();
  return query ? `${normalizedPath}?${query}` : normalizedPath;
}

function normalizeApiError(status, payload) {
  if (status >= 500) {
    return new ApiError({
      status,
      message: "Something went wrong on the server. Please try again later.",
      fieldErrors: {},
    });
  }

  const fieldErrors = {};
  let message = "";

  if (payload && typeof payload === "object") {
    const data = (payload);

    if (typeof data.message === "string" && data.message.trim()) {
      message = data.message;
    }

    if (data.errors && typeof data.errors === "object") {
      const errorsMap = (data.errors);
      const generalMessages = [];

      for (const [rawKey, rawMsgs] of Object.entries(errorsMap)) {
        const msgList = Array.isArray(rawMsgs)
          ? rawMsgs.map(String)
          : [String(rawMsgs)];
        const combined = msgList.join(" ");

        if (!rawKey) {
          generalMessages.push(combined);
        } else {
          const camelKey = toCamelCaseField(rawKey);
          fieldErrors[camelKey] = combined;
        }
      }

      if (!message) {
        if (generalMessages.length > 0) {
          message = generalMessages.join(" ");
        } else if (typeof data.title === "string" && data.title.trim()) {
          message = data.title;
        } else {
          message = "Please check the highlighted fields and try again.";
        }
      }
    } else if (!message && typeof data.title === "string" && data.title.trim()) {
      message = data.title;
    }
  }

  if (!message) {
    if (status === 401) message = "Authentication is required.";
    else if (status === 403) message = "You do not have permission to perform this action.";
    else if (status === 404) message = "The requested resource was not found.";
    else if (status === 409) message = "This request conflicts with existing data.";
    else if (status === 413) message = "The uploaded file is too large.";
    else if (status === 415) message = "Unsupported file format.";
    else message = `Request failed (HTTP ${status}).`;
  }

  return new ApiError({ status, message, fieldErrors });
}

export async function apiFetch(path, options = {}) {
  const { params, headers, body, skipAuthRedirect = false, ...rest } = options;
  const url = buildApiUrl(path, params);

  const isJsonBody =
    body !== undefined &&
    body !== null &&
    typeof body !== "string" &&
    !(body instanceof FormData);

  const response = await fetch(url, {
    credentials: "same-origin",
    headers: {
      Accept: "application/json",
      ...(isJsonBody ? { "Content-Type": "application/json" } : {}),
      ...headers,
    },
    body: isJsonBody ? JSON.stringify(body) : body,
    ...rest,
  });

  const rawText = await response.text();
  let parsed = null;
  if (rawText) {
    try {
      parsed = JSON.parse(rawText);
    } catch {
      parsed = { message: rawText };
    }
  }

  if (!response.ok) {
    const error = normalizeApiError(response.status, parsed);

    if (
      response.status === 401 &&
      !skipAuthRedirect &&
      typeof window !== "undefined"
    ) {
      const apiPath = url.split("?")[0];
      const isAuthCheckOrLogin =
        apiPath === "/api/auth/me" || apiPath === "/api/auth/login";

      if (!isAuthCheckOrLogin) {
        if (unauthorizedHandler) {
          unauthorizedHandler();
        }
        const currentPathname = window.location.pathname;
        if (!currentPathname.startsWith("/login")) {
          const next = `${currentPathname}${window.location.search}`;
          window.location.assign(`/login?next=${encodeURIComponent(next)}`);
        }
      }
    }

    throw error;
  }

  return (parsed);
}
