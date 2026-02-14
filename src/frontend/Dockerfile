# Build stage
FROM node:20-alpine AS builder
WORKDIR /app

# Copy package files for layer-cached install
COPY package.json package-lock.json* ./
RUN npm install

# Copy source files and build
COPY . .
ENV NEXT_PUBLIC_API_URL=http://api:5000
RUN npm run build

# Production stage
FROM node:20-alpine AS runner
WORKDIR /app
ENV NODE_ENV=production
ENV NEXT_PUBLIC_API_URL=http://api:5000

# Copy standalone output
COPY --from=builder /app/.next/standalone ./
COPY --from=builder /app/.next/static ./.next/static
COPY --from=builder /app/public ./public

EXPOSE 3000
ENV PORT=3000
CMD ["node", "server.js"]
