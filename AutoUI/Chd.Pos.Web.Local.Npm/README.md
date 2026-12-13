# Chd.Pos.Web.Local.Npm – React Frontend for the POS Demo

A minimal React application for testing the [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react) npm package with the [Chd.Pos.Api](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/AutoUI/Chd.Pos.Api) backend.

---

## 📝 Table of Contents

- [About](#about)
- [Requirements](#requirements)
- [Getting Started](#getting-started)
- [Testing Local Package Changes](#testing-local-package-changes)
- [Login Credentials](#login-credentials)
- [Project Structure](#project-structure)
- [Related Projects](#related-projects)

---

## About

This project exists so you can see `DynamicGrid`, `DynamicForm`, and `Login` changes in a real browser before publishing the npm package. It is not a production application — it is a test harness.

The app connects to `Chd.Pos.Api`, fetches all entity metadata on load, and renders a sidebar with entity links. Selecting an entity shows the `DynamicGrid`. Clicking Edit or Create opens the `DynamicForm`.

---

## ⚙️ Requirements

- Node.js 18+
- [Chd.Pos.Api](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/AutoUI/Chd.Pos.Api) running on `http://localhost:5218`

---

## 🚀 Getting Started

```powershell
cd AutoUI/Chd.Pos.Web.Local.Npm
npm install
npm start
```

The app runs on `http://localhost:3000`. API requests to `/api/*` are proxied to `http://localhost:5218` (configured in `package.json` via the `proxy` field).

---

## 🔄 Testing Local Package Changes

The package is installed from the npm registry as [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react). When you change something in the `qp-auto-ui-react` source and publish a new version, update this app with:

```powershell
cd path/to/Chd.Tutorials/AutoUI/Chd.Pos.Web.Local.Npm
npm install qp-auto-ui-react@latest
```

Then restart `npm start`. The browser will reload with the updated components.

---

## 🔑 Login Credentials

| Username | Password | Roles |
|---|---|---|
| Admin | test | User, Admin |
| Manager | test | User, Manager |
| User | test | User |

Role-based permissions are set on the DTOs in `Chd.Pos.Core`. Logging in as different users will show or hide the Create, Edit, and Delete buttons accordingly.

---

## 🏗️ Project Structure

```
Chd.Pos.Web.Local.Npm/
├── public/
│   └── index.html
├── src/
│   ├── App.tsx          # Main layout, auth state, entity routing
│   ├── index.tsx
│   └── pages/
│       └── MetadataDemo.tsx   # Raw metadata viewer
└── package.json
```

`App.tsx` is the best place to test new component props. The current version demonstrates `renderActions`, `renderCell`, `logo`, and `children` on `Login` and `DynamicForm`.

---

## 🔗 Related Projects

| Project | Description |
|---|---|
| [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) | .NET package behind the metadata API |
| [chd-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react) | The npm package being tested here |
| [AutoUI Demo](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/AutoUI/Chd.Pos.Api) | Backend API this app connects to |
| [CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) | All CHD tutorials, benchmarks, and test projects |

---

## 📄 License

MIT



