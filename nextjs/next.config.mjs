/** @type {import('next').NextConfig} */
const nextConfig = {
  // This folder has its own lockfile inside a larger repository.
  turbopack: { root: import.meta.dirname },
};

export default nextConfig;
