<script setup lang="ts">
import { nextTick, onBeforeUnmount, onMounted, ref } from "vue";
import { formatRegionalPrice, loadRegionalPricing } from "../utils/regionalPricing";

interface Vehicle {
    id: string;
    title: string;
    imageUrl?: string;
    price?: string;
    details: string[];
}

type JsonRecord = Record<string, unknown>;

const vehicles = ref<Vehicle[]>([]);
const loading = ref(true);
const errorMessage = ref("");
const carousel = ref<HTMLDivElement | null>(null);
const canScrollBack = ref(false);
const canScrollForward = ref(false);

let resizeObserver: ResizeObserver | undefined;

function asRecord(value: unknown): JsonRecord | undefined {
    return typeof value === "object" && value !== null && !Array.isArray(value)
        ? (value as JsonRecord)
        : undefined;
}

function readField(
    record: JsonRecord,
    aliases: string[],
): unknown {
    const fields = Object.entries(record);
    for (const alias of aliases) {
        const field = fields.find(
            ([key]) => key.toLowerCase() === alias.toLowerCase(),
        );
        if (field) return field[1];
    }
    return undefined;
}

function displayValue(value: unknown): string | undefined {
    if (typeof value === "string" && value.trim()) return value.trim();
    if (typeof value === "number" && Number.isFinite(value)) {
        return value.toLocaleString();
    }
    return undefined;
}

function formatMileage(value: unknown): string | undefined {
    const mileage = displayValue(value);
    return mileage ? `${mileage} miles` : undefined;
}

function formatPrice(value: unknown): string | undefined {
    if (typeof value !== "number" && typeof value !== "string") return undefined;
    const numericValue =
        typeof value === "number"
            ? value
            : Number(String(value).replace(/[^\d.-]/g, ""));
    if (!Number.isFinite(numericValue)) return displayValue(value);
    return formatRegionalPrice(numericValue);
}

function findVehicleCollection(payload: unknown): unknown[] | undefined {
    if (Array.isArray(payload)) return payload;

    const record = asRecord(payload);
    if (!record) return undefined;

    for (const key of ["vehicles", "items", "results", "data", "value"]) {
        const value = readField(record, [key]);
        if (Array.isArray(value)) return value;
        const collection = findVehicleCollection(value);
        if (collection) return collection;
    }

    return undefined;
}

function extractVehicles(payload: unknown): unknown[] {
    const collection = findVehicleCollection(payload);
    if (collection) return collection;

    const record = asRecord(payload);
    if (!record) {
        throw new Error("Vehicle API returned an unsupported response.");
    }

    const isVehicle = readField(record, [
        "make",
        "manufacturer",
        "brand",
        "model",
        "vehicleMake",
        "vehicleModel",
    ]);
    if (isVehicle !== undefined) return [record];

    throw new Error("Vehicle API returned an unsupported response.");
}

function toVehicle(value: unknown, index: number): Vehicle {
    const record = asRecord(value);
    if (!record) {
        throw new Error("Vehicle API returned an invalid vehicle record.");
    }

    const nestedVehicle = asRecord(readField(record, ["vehicle", "car"]));
    const fields = nestedVehicle ?? record;
    const identifier =
        displayValue(
            readField(record, ["id", "vehicleId", "reference"]) ??
                readField(fields, ["id", "vehicleId", "reference"]),
        ) ??
        String(index + 1);
    const make = displayValue(
        readField(fields, ["make", "manufacturer", "brand", "vehicleMake"]),
    );
    const model = displayValue(
        readField(fields, ["model", "vehicleModel"]),
    );
    const yearValue = readField(fields, ["year", "modelYear", "manufactureYear"]);
    const year =
        typeof yearValue === "number" && Number.isFinite(yearValue)
            ? String(yearValue)
            : displayValue(yearValue);
    const providedTitle = displayValue(
        readField(fields, ["name", "title", "vehicleName"]),
    );
    const title =
        providedTitle ??
        ([year, make, model].filter(Boolean).join(" ") || `Vehicle ${identifier}`);
    const priceValue = readField(fields, [
        "price",
        "askingPrice",
        "salePrice",
    ]);
    const price = formatPrice(priceValue);
    const imageUrl = displayValue(
        readField(fields, [
            "imageUrl",
            "image",
            "photoUrl",
            "thumbnailUrl",
            "vehicleImage",
        ]),
    );
    const detailFields: [string, unknown][] = [
        ["Registration", readField(fields, ["registration", "registrationNumber"])],
        ["Mileage", formatMileage(readField(fields, ["mileage", "odometer"]))],
        ["Fuel", readField(fields, ["fuelType", "fuel"])],
        ["Transmission", readField(fields, ["transmission", "gearbox"])],
    ];
    const details = detailFields.flatMap(([label, value]) => {
        const formattedValue = displayValue(value);
        return formattedValue ? [`${label}: ${formattedValue}`] : [];
    });

    return {
        id: identifier,
        title,
        imageUrl,
        price,
        details,
    };
}

function updateScrollControls() {
    const element = carousel.value;
    if (!element) {
        canScrollBack.value = false;
        canScrollForward.value = false;
        return;
    }

    canScrollBack.value = element.scrollLeft > 8;
    canScrollForward.value =
        element.scrollLeft + element.clientWidth < element.scrollWidth - 8;
}

function scrollVehicles(direction: -1 | 1) {
    const element = carousel.value;
    if (!element) return;

    element.scrollBy({
        left: direction * Math.max(element.clientWidth * 0.85, 280),
        behavior: window.matchMedia("(prefers-reduced-motion: reduce)").matches
            ? "instant"
            : "smooth",
    });
}

function hideBrokenImage(event: Event) {
    if (event.currentTarget instanceof HTMLImageElement) {
        event.currentTarget.hidden = true;
    }
}

async function loadVehicles() {
    loading.value = true;
    errorMessage.value = "";

    try {
        const response = await fetch("/api/order/vehicle", {
            credentials: "same-origin",
            cache: "no-store",
            headers: { Accept: "application/json" },
        });

        if (!response.ok) {
            throw new Error(`Unable to load vehicles (HTTP ${response.status}).`);
        }

        const payload: unknown = await response.json();
        vehicles.value = extractVehicles(payload).map(toVehicle);
    } catch (error) {
        errorMessage.value =
            error instanceof Error ? error.message : "Unable to load vehicles.";
    } finally {
        loading.value = false;
        await nextTick();

        if (carousel.value && !resizeObserver) {
            resizeObserver = new ResizeObserver(updateScrollControls);
            resizeObserver.observe(carousel.value);
        }
        updateScrollControls();
    }
}

onMounted(() => {
    void loadRegionalPricing().then(loadVehicles);
});

onBeforeUnmount(() => {
    resizeObserver?.disconnect();
});
</script>

<template>
    <section class="car-carousel" aria-labelledby="vehicles-title">
        <div class="carousel-heading">
            <div>
                <p class="carousel-eyebrow">Inventory</p>
                <h2 id="vehicles-title">Your vehicles</h2>
            </div>
            <p v-if="!loading && !errorMessage" class="vehicle-count">
                {{ vehicles.length }} {{ vehicles.length === 1 ? "vehicle" : "vehicles" }}
            </p>
        </div>

        <p v-if="loading" class="carousel-state" role="status">
            <span class="loading-spinner" aria-hidden="true"></span>
            Loading vehicles...
        </p>

        <div v-else-if="errorMessage" class="carousel-state carousel-error" role="alert">
            <div>
                <h3>Couldn't load vehicles</h3>
                <p>{{ errorMessage }}</p>
            </div>
            <button type="button" class="retry-button" @click="loadVehicles">
                Try again
            </button>
        </div>

        <p v-else-if="vehicles.length === 0" class="carousel-state" role="status">
            No vehicles found.
        </p>

        <template v-else>
            <div
                class="carousel-controls"
                role="group"
                aria-label="Vehicle carousel controls"
            >
                <button
                    v-if="canScrollBack || canScrollForward"
                    type="button"
                    aria-label="Scroll to previous vehicles"
                    :disabled="!canScrollBack"
                    @click="scrollVehicles(-1)"
                >
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                        <path d="m15 18-6-6 6-6" />
                    </svg>
                </button>
                <button
                    v-if="canScrollBack || canScrollForward"
                    type="button"
                    aria-label="Scroll to next vehicles"
                    :disabled="!canScrollForward"
                    @click="scrollVehicles(1)"
                >
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                        <path d="m9 18 6-6-6-6" />
                    </svg>
                </button>
            </div>

            <div
                ref="carousel"
                class="vehicle-track"
                role="region"
                aria-label="Vehicles"
                @scroll="updateScrollControls"
            >
                <article
                    v-for="vehicle in vehicles"
                    :key="vehicle.id"
                    class="vehicle-card"
                >
                    <div class="vehicle-image">
                        <div class="vehicle-image-placeholder" aria-hidden="true">
                            <svg viewBox="0 0 48 48" fill="none">
                                <path
                                    d="m8 26 3-9a4 4 0 0 1 4-3h18a4 4 0 0 1 4 3l3 9v11h-4v-5H12v5H8V26Z"
                                    stroke="currentColor"
                                    stroke-width="2"
                                    stroke-linejoin="round"
                                />
                                <path
                                    d="M11 26h26M16 20h16"
                                    stroke="currentColor"
                                    stroke-width="2"
                                    stroke-linecap="round"
                                />
                                <circle cx="15" cy="28" r="2" fill="currentColor" />
                                <circle cx="33" cy="28" r="2" fill="currentColor" />
                            </svg>
                        </div>
                        <img
                            v-if="vehicle.imageUrl"
                            :src="vehicle.imageUrl"
                            :alt="vehicle.title"
                            loading="lazy"
                            @error="hideBrokenImage"
                        />
                    </div>

                    <div class="vehicle-details">
                        <div class="vehicle-title-row">
                            <h3>{{ vehicle.title }}</h3>
                            <p v-if="vehicle.price" class="vehicle-price">
                                {{ vehicle.price }}
                            </p>
                        </div>
                        <ul v-if="vehicle.details.length" class="vehicle-specs">
                            <li v-for="detail in vehicle.details" :key="detail">
                                {{ detail }}
                            </li>
                        </ul>
                    </div>
                </article>
            </div>
        </template>
    </section>
</template>

<style>
.car-carousel {
    width: 100%;
    min-width: 0;
    padding: clamp(18px, 3vw, 28px);
    border: 1px solid var(--border);
    border-radius: 24px;
    background: var(--card-bg);
    box-shadow:
        0 20px 55px rgba(50, 69, 255, 0.1),
        0 5px 16px rgba(17, 24, 39, 0.06);
    backdrop-filter: blur(18px);
}

.carousel-heading {
    display: flex;
    align-items: end;
    justify-content: space-between;
    gap: 16px;
    margin-bottom: 20px;
}

.carousel-eyebrow {
    margin-bottom: 5px;
    color: var(--primary);
    font-size: 0.72rem;
    font-weight: 700;
    letter-spacing: 0.14em;
    text-transform: uppercase;
}

.carousel-heading h2 {
    margin: 0;
    font-size: clamp(1.35rem, 3vw, 1.8rem);
    font-weight: 650;
    letter-spacing: -0.035em;
}

.vehicle-count {
    color: var(--text-muted);
    font-size: 0.85rem;
    font-weight: 400;
    white-space: nowrap;
}

.carousel-state {
    display: flex;
    min-height: 120px;
    align-items: center;
    justify-content: center;
    gap: 12px;
    padding: 24px;
    border: 1px dashed var(--border);
    border-radius: 16px;
    color: var(--text-muted);
    font-weight: 400;
    text-align: center;
}

.carousel-error {
    justify-content: space-between;
    border-style: solid;
    border-color: rgba(216, 51, 51, 0.24);
    color: var(--text);
    text-align: left;
}

.carousel-error h3 {
    margin-bottom: 5px;
    font-size: 1rem;
}

.carousel-error p {
    color: var(--text-muted);
    font-size: 0.9rem;
    font-weight: 400;
}

.loading-spinner {
    width: 20px;
    height: 20px;
    border: 2px solid var(--border);
    border-top-color: var(--primary);
    border-radius: 50%;
    animation: carousel-spin 700ms linear infinite;
}

@keyframes carousel-spin {
    to {
        transform: rotate(360deg);
    }
}

.retry-button,
.carousel-controls button {
    display: inline-grid;
    min-width: 40px;
    min-height: 40px;
    place-items: center;
    border: 1px solid var(--border);
    border-radius: 12px;
    background: var(--surface);
    color: var(--text);
    cursor: pointer;
    font: inherit;
}

.retry-button {
    padding: 0 16px;
    color: var(--primary);
    font-size: 0.9rem;
    white-space: nowrap;
}

.retry-button:hover,
.carousel-controls button:not(:disabled):hover {
    border-color: var(--primary);
    box-shadow: 0 5px 14px rgba(50, 69, 255, 0.12);
}

.carousel-controls {
    display: flex;
    justify-content: flex-end;
    gap: 8px;
    min-height: 40px;
    margin-bottom: 12px;
}

.carousel-controls button:disabled {
    cursor: default;
    opacity: 0.4;
}

.carousel-controls svg {
    width: 20px;
    height: 20px;
    fill: none;
    stroke: currentColor;
    stroke-linecap: round;
    stroke-linejoin: round;
    stroke-width: 2;
}

.vehicle-track {
    display: flex;
    gap: 16px;
    overflow-x: auto;
    padding: 2px 2px 14px;
    scroll-behavior: smooth;
    scroll-snap-type: x mandatory;
    scrollbar-color: var(--border) transparent;
    scrollbar-width: thin;
}

.vehicle-card {
    flex: 0 0 clamp(240px, 32%, 320px);
    min-width: 0;
    overflow: hidden;
    border: 1px solid var(--border);
    border-radius: 18px;
    background: var(--surface);
    scroll-snap-align: start;
}

.vehicle-image {
    position: relative;
    display: grid;
    height: 190px;
    place-items: center;
    overflow: hidden;
    background:
        radial-gradient(circle at 75% 20%, rgba(188, 82, 238, 0.2), transparent 35%),
        linear-gradient(145deg, rgba(50, 69, 255, 0.1), rgba(188, 82, 238, 0.12));
}

.vehicle-image-placeholder {
    display: grid;
    width: 76px;
    height: 76px;
    place-items: center;
    border: 1px solid var(--border);
    border-radius: 22px;
    background: var(--card-bg);
    color: var(--primary);
}

.vehicle-image-placeholder svg {
    width: 48px;
    height: 48px;
}

.vehicle-image img {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    object-fit: cover;
}

.vehicle-image img[hidden] {
    display: none;
}

.vehicle-details {
    padding: 16px;
}

.vehicle-title-row {
    display: flex;
    align-items: baseline;
    justify-content: space-between;
    gap: 12px;
}

.vehicle-title-row h3 {
    overflow: hidden;
    font-size: 1rem;
    font-weight: 650;
    text-overflow: ellipsis;
    white-space: nowrap;
}

.vehicle-price {
    color: var(--primary);
    font-size: 0.9rem;
    font-weight: 650;
    white-space: nowrap;
}

.vehicle-specs {
    display: flex;
    flex-wrap: wrap;
    gap: 6px;
    margin-top: 12px;
    list-style: none;
}

.vehicle-specs li {
    padding: 5px 9px;
    border: 1px solid var(--border);
    border-radius: 999px;
    color: var(--text-muted);
    font-size: 0.75rem;
    font-weight: 400;
}

@media (max-width: 600px) {
    .carousel-error {
        align-items: flex-start;
        flex-direction: column;
    }

    .vehicle-card {
        flex-basis: min(84vw, 320px);
    }

    .vehicle-image {
        height: 170px;
    }
}

@media (prefers-reduced-motion: reduce) {
    .loading-spinner {
        animation: none;
    }

    .vehicle-track {
        scroll-behavior: auto;
    }
}
</style>