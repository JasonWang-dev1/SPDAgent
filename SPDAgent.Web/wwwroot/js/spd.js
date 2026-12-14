// SPD 智能体 · 浏览器端辅助脚本
// 仅承担两件事：读取/写入本机偏好（记住工号）、调用登录登出接口

window.spd = (() => {
  const REMEMBER_KEY = "spd.rememberedUser";

  async function request(url, body) {
    try {
      const response = await fetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "same-origin",
        body: JSON.stringify(body ?? {})
      });

      const text = await response.text();
      if (!text) {
        return JSON.stringify({ ok: response.ok });
      }

      return text;
    } catch (error) {
      return JSON.stringify({
        ok: false,
        message: "无法连接认证服务，请检查网络或稍后重试。"
      });
    }
  }

  return {
    /** 登录：返回 JSON 字符串，由 Blazor 反序列化 */
    login: (username, password, rememberMe) =>
      request("/api/auth/login", { username, password, rememberMe }),

    rememberedUser: () => {
      try {
        return window.localStorage.getItem(REMEMBER_KEY) ?? "";
      } catch {
        return "";
      }
    },

    rememberUser: (username) => {
      try {
        if (username) {
          window.localStorage.setItem(REMEMBER_KEY, username);
        } else {
          window.localStorage.removeItem(REMEMBER_KEY);
        }
      } catch {
        /* 隐私模式下忽略 */
      }
    },

    /** 指针跟随高光：把指针位置写入卡片 CSS 变量 */
    trackPointer: (element) => {
      if (!element) {
        return;
      }

      element.addEventListener("pointermove", (event) => {
        const rect = element.getBoundingClientRect();
        element.style.setProperty("--mx", `${((event.clientX - rect.left) / rect.width) * 100}%`);
        element.style.setProperty("--my", `${((event.clientY - rect.top) / rect.height) * 100}%`);
      });
    }
  };
})();
