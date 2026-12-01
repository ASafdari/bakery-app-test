# Web baselines (Playwright toHaveScreenshot, tagged @visual) are rendered only in this
# image, locally and in CI, so fonts and antialiasing match. The Playwright tag equals
# web/package.json's @playwright/test (1.65.2). Fonts are self-hosted by the app.
# The glibc (Debian) build of Bun: the Alpine one is linked against musl and won't run on Ubuntu.
FROM oven/bun:1.4.5-slim@sha256:b780593f3e10918cbdaec3d5a08d52224b9198069a65eb47812085c2ec007643 AS bun
FROM mcr.microsoft.com/playwright:v1.65.2-noble@sha256:d25b33f3d4d72b7cdc149823ebe8ced8df5d9cd2ceb543cfc92e1bfac071d2e5
COPY --from=bun /usr/local/bin/bun /usr/local/bin/bun
WORKDIR /work
