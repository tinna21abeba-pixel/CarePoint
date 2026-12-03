module.exports = {
  content: [
    "./src/app/**/*.{js,jsx}",
    "./src/components/**/*.{js,jsx}",
    "./src/features/**/*.{js,jsx}",
    "./src/lib/**/*.{js,jsx}",
  ],
  theme: {
    extend: {
      colors: {
        primary: "#1565D8",
        bright: "#1E63F0",
        navy: "#0B1B3F",
        muted: "#3F4B66",
        surface: "#FFFFFF",
        "sky-50": "#F2F7FF",
        "sky-100": "#E6F0FF",
        danger: "#EF4444",
        star: "#FBBF24",
      },
      fontFamily: {
        sans: ["var(--font-plus-jakarta)", "ui-sans-serif", "system-ui", "sans-serif"],
      },
      boxShadow: {
        card: "0 10px 30px rgba(21,101,216,0.12)",
      },
      borderRadius: {
        card: "1.25rem",
        pill: "9999px",
      },
    },
  },
  plugins: [],
};
