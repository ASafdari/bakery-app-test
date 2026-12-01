# Web baselines (Playwright toHaveScreenshot, tagged @visual) are rendered only in this
# image, locally and in CI, so fonts and antialiasing match. The Playwright tag equals
# web/package.json's @playwright/test (1.65.2). Fonts are self-hosted by the app.
FROM oven/bun:1.4.5-alpine@sha256:da816670775f4c2b4e990b6b1847cf5540dcdc721a42033dd331ce7a88ba6a3b AS bun
FROM mcr.microsoft.com/playwright:v1.65.2-noble@sha256:d25b33f3d4d72b7cdc149823ebe8ced8df5d9cd2ceb543cfc92e1bfac071d2e5
COPY --from=bun /usr/local/bin/bun /usr/local/bin/bun
WORKDIR /work
