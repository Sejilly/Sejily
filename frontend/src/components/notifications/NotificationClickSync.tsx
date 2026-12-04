
"use client";

import {
  useCallback,
  useEffect,
  useRef,
} from "react";

import { getToken } from "@/lib/api/client";

import {
  listNotifications,
  markRead,
} from "@/lib/api/notifications";

import {
  NOTIFICATIONS_EVENT,
} from "@/lib/push/webPush";

import { ROUTES } from "@/lib/routes";

const BASE_PATH = (
  process.env.NEXT_PUBLIC_BASE_PATH || "/Sejily"
).replace(/\/+$/, "");

function continuePushAfterLogin(currentUrl: URL) {
  const pathWithoutBase =
    currentUrl.pathname.startsWith(`${BASE_PATH}/`)
      ? currentUrl.pathname.slice(BASE_PATH.length)
      : currentUrl.pathname;

  const returnTo =
    `${pathWithoutBase}${currentUrl.search}${currentUrl.hash}`;

  const loginUrl = new URL(
    `${BASE_PATH}${ROUTES.login}`,
    window.location.origin
  );

  loginUrl.searchParams.set("returnTo", returnTo);

  window.location.replace(loginUrl.toString());
}

export function NotificationClickSync() {
  const processing = useRef(false);

  const syncClickedNotification = useCallback(async () => {
    if (processing.current) return;

    const currentUrl = new URL(window.location.href);

    const notificationId =
      currentUrl.searchParams.get("notificationId");

    const requestId =
      currentUrl.searchParams.get("request");

    const fromPush =
      currentUrl.searchParams.get("fromPush") === "1";

    if (!notificationId && !requestId) return;

    if (!getToken()) {
      if (fromPush) {
        continuePushAfterLogin(currentUrl);
      }

      return;
    }

    processing.current = true;

    try {
      let markedOrAlreadyRead = false;

      // First try using the exact notification ID.
      if (notificationId) {
        try {
          await markRead(notificationId);
          markedOrAlreadyRead = true;
        } catch (error) {
          if (!requestId) throw error;

          console.warn(
            "Marking notification by ID failed; trying requestId",
            error
          );
        }
      }

      // Fallback: find the notification using its request ID.
      if (!markedOrAlreadyRead && requestId) {
        const page = await listNotifications(null, 50);

        const matching = page.items.find(
          (item) => item.requestId === requestId
        );

        if (matching && !matching.read) {
          await markRead(matching.id);
          markedOrAlreadyRead = true;
        } else if (matching?.read) {
          markedOrAlreadyRead = true;
        }
      }

      if (markedOrAlreadyRead) {
        const nextUrl = new URL(window.location.href);

        nextUrl.searchParams.delete("notificationId");
        nextUrl.searchParams.delete("fromPush");

        window.history.replaceState(
          window.history.state,
          "",
          `${nextUrl.pathname}${nextUrl.search}${nextUrl.hash}`
        );

        // Notify the in-app notifications menu.
        window.dispatchEvent(
          new Event(NOTIFICATIONS_EVENT)
        );
      }
    } catch (error) {
      console.error(
        "Could not mark the opened push notification as read:",
        error
      );
    } finally {
      processing.current = false;
    }
  }, []);

  useEffect(() => {
    void syncClickedNotification();

    const onReturn = () => {
      void syncClickedNotification();
    };

    const onVisibilityChange = () => {
      if (!document.hidden) onReturn();
    };

    window.addEventListener("focus", onReturn);
    window.addEventListener("pageshow", onReturn);
    window.addEventListener("popstate", onReturn);

    document.addEventListener(
      "visibilitychange",
      onVisibilityChange
    );

    return () => {
      window.removeEventListener("focus", onReturn);
      window.removeEventListener("pageshow", onReturn);
      window.removeEventListener("popstate", onReturn);

      document.removeEventListener(
        "visibilitychange",
        onVisibilityChange
      );
    };
  }, [syncClickedNotification]);

  return null;
}
