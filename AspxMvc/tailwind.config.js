/** @type {import('tailwindcss').Config} */
module.exports = {
  prefix: "tw-",
  content: [
    "./*.{aspx,ascx,master,html}",
    "./Compras/**/*.{aspx,ascx,html,js}",
    "./GestionTributaria/**/*.{aspx,ascx,html,js}",
    "./Mantenimientos/**/*.{aspx,ascx,html,js}",
    "./PaginasUsuarios/**/*.{aspx,ascx,html,js}",
    "./Views/**/*.{cshtml,html,js}",
    "./Scripts/**/*.js"
  ],
  theme: {
    extend: {
      colors: {
        corp: {
          bg: "#eef3f7",
          surface: "#ffffff",
          border: "#d8e2eb",
          text: "#102033",
          muted: "#607285",
          primary: "#0e6687",
          "primary-dark": "#0a354d",
          accent: "#247a66",
          warning: "#b46f14",
          danger: "#b42318",
          success: "#1f7a4d"
        }
      },
      boxShadow: {
        corp: "0 18px 42px rgba(13, 37, 56, 0.11)",
        "corp-soft": "0 10px 24px rgba(13, 37, 56, 0.075)"
      },
      borderRadius: {
        corp: "8px"
      }
    }
  },
  corePlugins: {
    preflight: false
  }
};
