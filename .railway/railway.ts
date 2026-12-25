import { defineRailway, github, project, service, volume } from "railway/iac";

// How the website runs on Railway, written down so it can be checked and rebuilt.
// Railway does NOT read this file when it deploys: production keeps its own copy of these settings.
// `railway config plan` compares the two; `railway config apply` changes production.
// How to use it: docs/deployment-railway.md, "Railway settings in the repo".
export default defineRailway(() => {
  // The site's own files: ops, analytics and (later) the main database.
  const data = volume("companypaisa-volume", {
    region: "us-west2",
    sizeMB: 50000,
    allowOnlineResize: true,
    alerts: { usage: { "80": {}, "95": {}, "100": {} } },
  });

  const web = service("CompanyPaisa", {
    // Deploys main once the GitHub checks pass.
    source: github("mzeeshanu/CompanyPaisa", { branch: "main", checkSuites: true }),
    build: { buildEnvironment: "V3", builder: "DOCKERFILE" }, // the Dockerfile at the top of the repo

    // A new version goes live only after /health answers.
    // Restarts aren't listed because Railway's default is what we want: on failure, up to 10 times.
    healthcheck: "/health",
    healthcheckTimeout: 120,

    replicas: { "us-west2": 1 }, // One only: SQLite on a volume can't be shared between copies.
    // Removing this would detach the site's data. The schedules are Railway's own snapshots.
    volumeMounts: { "/data-volume": { ...data, backupSchedules: ["DAILY", "WEEKLY", "MONTHLY"] } },
    domains: ["admin.companypaisa.com", "companypaisa.com", "www.companypaisa.com"],
    networking: { privateNetworkEndpoint: "companypaisa" },
  });

  return project("Company and Paisa", {
    // Variables, secrets included, live only in Railway. This file never reads or changes them.
    variables: { managed: false },
    resources: [data, web],
  });
});
