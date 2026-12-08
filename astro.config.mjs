// @ts-check
import { defineConfig } from 'astro/config';
import vue from '@astrojs/vue';

// https://astro.build/config
export default defineConfig({
	integrations: [vue()],
	vite: {
		server: {
			proxy: {
				"/api": {
					target: "http://127.0.0.1:5069",
					changeOrigin: true,
					rewrite: (path) => path.replace(/^\/api/, ""),
				},
			},
		},
	},
});
