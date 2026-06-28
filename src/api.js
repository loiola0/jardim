const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL || "/api").replace(/\/$/, "");
const AUTH_STORAGE_KEY = "jzt-auth-session-v1";

let authSession = loadAuthSession();

function loadAuthSession() {
  try {
    return JSON.parse(localStorage.getItem(AUTH_STORAGE_KEY)) || null;
  } catch {
    return null;
  }
}

function saveAuthSession(session) {
  authSession = session;
  if (!session) {
    localStorage.removeItem(AUTH_STORAGE_KEY);
    return;
  }

  localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(session));
}

export function getAuthSession() {
  return authSession;
}

async function request(path, options = {}) {
  const { admin, headers, retry = true, ...fetchOptions } = options;
  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...fetchOptions,
    headers: {
      "Content-Type": "application/json",
      ...(admin && authSession?.accessToken
        ? { Authorization: `Bearer ${authSession.accessToken}` }
        : {}),
      ...headers,
    },
  });

  if (response.status === 401 && admin && retry && authSession?.refreshToken) {
    const refreshed = await refreshSession();
    if (refreshed) {
      return request(path, { ...options, retry: false });
    }
  }

  if (!response.ok) {
    let message = "Não foi possível concluir a operação.";
    try {
      const problem = await response.json();
      message = problem.detail || problem.title || message;
    } catch {
      message = `${message} (${response.status})`;
    }
    const error = new Error(message);
    error.apiStatus = response.status;
    throw error;
  }

  if (response.status === 204) return null;
  return response.json();
}

async function refreshSession() {
  try {
    const result = await request("/auth/refresh", {
      method: "POST",
      retry: false,
      body: JSON.stringify({ refreshToken: authSession.refreshToken }),
    });
    saveAuthSession(result);
    return result;
  } catch {
    saveAuthSession(null);
    return null;
  }
}

function normalizeTime(time) {
  return time?.length === 5 ? `${time}:00` : time;
}

export function mapApiBooking(item) {
  return {
    id: item.protocol || item.id,
    name: item.name,
    email: item.email,
    phone: item.phone,
    city: item.city,
    type: item.type,
    typeId: item.typeId,
    date: item.date,
    visitDate: item.visitDate,
    time: item.time,
    people: item.people,
    status: item.status,
    statusId: item.statusId,
    approvalStatus: item.approvalStatus,
    approvalStatusId: item.approvalStatusId,
    schoolResponsibleName: item.schoolResponsibleName,
    studentsCount: item.studentsCount,
    requesterIpAddress: item.requesterIpAddress,
    rejectionReason: item.rejectionReason,
    createdAtUtc: item.createdAtUtc,
  };
}

export async function login(email, password) {
  const result = await request("/auth/login", {
    method: "POST",
    retry: false,
    body: JSON.stringify({ email, password }),
  });
  saveAuthSession(result);
  return result;
}

export async function logout() {
  const refreshToken = authSession?.refreshToken;
  try {
    if (refreshToken) {
      await request("/auth/logout", {
        method: "POST",
        admin: true,
        retry: false,
        body: JSON.stringify({ refreshToken }),
      });
    }
  } finally {
    saveAuthSession(null);
  }
}

export async function fetchMe() {
  return request("/auth/me", { admin: true });
}

export async function fetchAdminBookings() {
  const result = await request("/admin/bookings?page=1&pageSize=100", {
    admin: true,
  });
  return result.items.map(mapApiBooking);
}

export async function fetchDashboard() {
  return request("/admin/dashboard", { admin: true });
}

export async function fetchAuditLogs() {
  const result = await request("/admin/audit-logs?page=1&pageSize=20", {
    admin: true,
  });
  return result.items;
}

export async function createBooking(payload) {
  const result = await request("/bookings", {
    method: "POST",
    body: JSON.stringify({
      visitType: payload.visitType,
      visitDate: payload.visitDate,
      startTime: normalizeTime(payload.startTime),
      people: payload.people,
      visitorName: payload.visitorName,
      visitorEmail: payload.visitorEmail,
      visitorPhone: payload.visitorPhone,
      visitorCity: payload.visitorCity,
      schoolResponsibleName: payload.schoolResponsibleName || null,
      notes: payload.notes || null,
    }),
  });

  return mapApiBooking(result);
}

export async function updateBookingStatus(protocol, status) {
  const result = await request(`/admin/bookings/${encodeURIComponent(protocol)}/status`, {
    method: "PATCH",
    admin: true,
    body: JSON.stringify({ status }),
  });

  return mapApiBooking(result);
}

export async function approveSchoolVisit(protocol) {
  const result = await request(`/admin/bookings/${encodeURIComponent(protocol)}/approve`, {
    method: "POST",
    admin: true,
    body: JSON.stringify({}),
  });

  return mapApiBooking(result);
}

export async function rejectSchoolVisit(protocol, reason) {
  const result = await request(`/admin/bookings/${encodeURIComponent(protocol)}/reject`, {
    method: "POST",
    admin: true,
    body: JSON.stringify({ reason }),
  });

  return mapApiBooking(result);
}
