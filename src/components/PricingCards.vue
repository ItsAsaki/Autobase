<!--
ADAPTED BY ASAKI
From Uiverse.io by emmanuelh-dev - https://uiverse.io/emmanuelh-dev/orange-cougar-98
MIT License, Copyright (c) emmanuelh-dev (Emmanuel Hernandez)
-->
<script setup lang="ts">
import { nextTick, onMounted, onUnmounted, ref, watch } from "vue";

type Currency = "GBP" | "USD" | "EUR" | "JPY";
type PricingPlanBase = {
    id: string;
    name: string;
    tagline: string;
    minTeamSize?: number;
    maxTeamSize?: number;
};
type PricingPlan =
    | (PricingPlanBase & {
          monthlyPriceGbp: number;
          annualDiscountPercent?: number;
          href: string;
          contactForQuote?: never;
      })
    | (PricingPlanBase & {
          contactForQuote: string;
          monthlyPriceGbp?: never;
          annualDiscountPercent?: never;
          href?: never;
      });
type PricedPlan = Extract<PricingPlan, { monthlyPriceGbp: number }>;
type QuotePlan = Extract<PricingPlan, { contactForQuote: string }>;
type ExchangeRateResponse = {
    result?: string;
    base_code?: string;
    rates?: Record<string, number>;
};

const props = defineProps<{ plans: PricingPlan[] }>();

const currencies: { code: Currency; label: string }[] = [
    { code: "GBP", label: "GBP (£)" },
    { code: "USD", label: "USD ($)" },
    { code: "EUR", label: "EUR (€)" },
    { code: "JPY", label: "JPY (¥)" },
];
const euroRegions = new Set([
    "AD", "AT", "AX", "BE", "BG", "BL", "CY", "DE", "EE", "ES", "FI", "FR",
    "GF", "GP", "GR", "HR", "IE", "IT", "LT", "LU", "LV", "MC", "ME", "MF",
    "MQ", "MT", "NL", "PM", "PT", "RE", "SI", "SK", "SM", "TF", "VA", "WF",
    "XK", "YT",
]);
const selectedCurrency = ref<Currency>("GBP");
const rates = ref<Partial<Record<Currency, number>>>({ GBP: 1 });
const loading = ref(true);
const rateError = ref("");
const pricingCarousel = ref<HTMLDivElement | null>(null);
const hasHorizontalOverflow = ref(false);
const canScrollBackward = ref(false);
const canScrollForward = ref(false);

function updateCarouselControls() {
    const carousel = pricingCarousel.value;
    if (!carousel) return;

    const maxScroll = carousel.scrollWidth - carousel.clientWidth;
    const scrollEdgeTolerance = 16;
    hasHorizontalOverflow.value = maxScroll > scrollEdgeTolerance;
    canScrollBackward.value = carousel.scrollLeft > scrollEdgeTolerance;
    canScrollForward.value =
        carousel.scrollLeft < maxScroll - scrollEdgeTolerance;
}

function scrollPricingCards(direction: -1 | 1) {
    const carousel = pricingCarousel.value;
    if (!carousel) return;

    const firstCard = carousel.querySelector<HTMLElement>(".pricing-card");
    const gap = Number.parseFloat(getComputedStyle(carousel).columnGap) || 0;
    const distance = (firstCard?.getBoundingClientRect().width ?? carousel.clientWidth) + gap;
    const behavior = window.matchMedia("(prefers-reduced-motion: reduce)").matches
        ? "auto"
        : "smooth";

    carousel.scrollBy({ left: direction * distance, behavior });
}

function getCurrencyFromBrowserLocale(): Currency {
    const locales = navigator.languages.length
        ? navigator.languages
        : [navigator.language];

    for (const locale of locales) {
        try {
            const region = new Intl.Locale(locale).region;
            if (region === "US") return "USD";
            if (region === "JP") return "JPY";
            if (region === "GB") return "GBP";
            if (region && euroRegions.has(region)) return "EUR";
        } catch {
            // Skip malformed locale entries and try the next one.
        }
    }

    return "GBP";
}

function formatPrice(monthlyPriceGbp: number, months: number, discount = 0) {
    const rate = rates.value[selectedCurrency.value];
    if (rate === undefined) return "…";

    return new Intl.NumberFormat(undefined, {
        style: "currency",
        currency: selectedCurrency.value,
    }).format(monthlyPriceGbp * rate * months * (1 - discount));
}

function isQuotePlan(plan: PricingPlan): plan is QuotePlan {
    return "contactForQuote" in plan;
}

function getAnnualDiscountPercent(plan: PricedPlan) {
    const discountPercent = plan.annualDiscountPercent ?? 10;
    if (
        !Number.isFinite(discountPercent) ||
        discountPercent < 0 ||
        discountPercent > 100
    ) {
        throw new RangeError(
            `Annual discount for ${plan.name} must be between 0 and 100.`,
        );
    }

    return discountPercent;
}

function getTeamSizeTag(plan: PricingPlan) {
    const min = plan.minTeamSize;
    const max = plan.maxTeamSize;

    if (min === undefined && max === undefined) {
        return isQuotePlan(plan) ? "Team size: tailored" : undefined;
    }

    if (min !== undefined && (!Number.isInteger(min) || min < 1)) {
        throw new RangeError(
            `Minimum team size for ${plan.name} must be a positive integer.`,
        );
    }
    if (max !== undefined && (!Number.isInteger(max) || max < 1)) {
        throw new RangeError(
            `Maximum team size for ${plan.name} must be a positive integer.`,
        );
    }
    if (min !== undefined && max !== undefined && min > max) {
        throw new RangeError(
            `Minimum team size for ${plan.name} cannot exceed its maximum.`,
        );
    }

    if (min !== undefined && max !== undefined) {
        return `Team size: ${min}–${max} ${max === 1 ? "member" : "members"}`;
    }
    if (min !== undefined) {
        return `Team size: ${min}+ members`;
    }

    return `Team size: up to ${max} ${max === 1 ? "member" : "members"}`;
}

onMounted(async () => {
    selectedCurrency.value = getCurrencyFromBrowserLocale();
    await nextTick();
    updateCarouselControls();
    window.addEventListener("resize", updateCarouselControls);

    try {
        const response = await fetch("https://open.er-api.com/v6/latest/GBP", {
            cache: "no-store",
        });
        if (!response.ok) {
            throw new Error(
                `Exchange rate request failed (HTTP ${response.status})`,
            );
        }

        const data = (await response.json()) as ExchangeRateResponse;
        if (
            data.result !== "success" ||
            data.base_code !== "GBP" ||
            !data.rates
        ) {
            throw new Error("The exchange rate response was invalid.");
        }

        const exchangeRates: Record<Currency, number> = {
            GBP: data.rates.GBP,
            USD: data.rates.USD,
            EUR: data.rates.EUR,
            JPY: data.rates.JPY,
        };
        for (const currency of currencies) {
            const rate = exchangeRates[currency.code];
            if (!Number.isFinite(rate) || rate <= 0) {
                throw new Error(`No valid exchange rate for ${currency.code}.`);
            }
        }

        rates.value = exchangeRates;
    } catch (error) {
        console.error("Unable to load pricing exchange rates.", error);
        selectedCurrency.value = "GBP";
        rates.value = { GBP: 1 };
        rateError.value = "Live rates unavailable. Prices are shown in GBP.";
    } finally {
        loading.value = false;
    }
});

watch(
    () => props.plans.length,
    async () => {
        await nextTick();
        updateCarouselControls();
    },
);

onUnmounted(() => {
    window.removeEventListener("resize", updateCarouselControls);
});
</script>

<template>
    <div class="pricing-list">
        <p v-if="loading || rateError" class="pricing-rate-status" aria-live="polite">
            {{ rateError || "Loading exchange rates..." }}
        </p>
        <div
            v-if="hasHorizontalOverflow"
            class="pricing-carousel-controls"
            aria-label="Pricing card navigation"
        >
            <span>Explore plans</span>
            <div class="pricing-carousel-arrows">
                <button
                    v-if="canScrollBackward"
                    type="button"
                    aria-label="Scroll to previous pricing plan"
                    @click="scrollPricingCards(-1)"
                >
                    <svg
                        viewBox="0 0 24 24"
                        fill="none"
                        stroke="currentColor"
                        stroke-width="2"
                        stroke-linecap="round"
                        stroke-linejoin="round"
                        aria-hidden="true"
                    >
                        <path d="m15 18-6-6 6-6" />
                    </svg>
                </button>
                <button
                    v-if="canScrollForward"
                    type="button"
                    aria-label="Scroll to next pricing plan"
                    @click="scrollPricingCards(1)"
                >
                    <svg
                        viewBox="0 0 24 24"
                        fill="none"
                        stroke="currentColor"
                        stroke-width="2"
                        stroke-linecap="round"
                        stroke-linejoin="round"
                        aria-hidden="true"
                    >
                        <path d="m9 18 6-6-6-6" />
                    </svg>
                </button>
            </div>
        </div>
        <div
            ref="pricingCarousel"
            class="pricing-carousel"
            @scroll="updateCarouselControls"
            role="region"
            aria-label="Pricing plans"
            tabindex="0"
        >
            <article
                v-for="plan in props.plans"
                :key="plan.id"
                class="pricing-card"
                :aria-labelledby="`tier-${plan.id}`"
            >
                <div class="pricing-card-content">
                    <div class="pricing-card-header">
                        <div class="pricing-card-details">
                            <h2 :id="`tier-${plan.id}`">{{ plan.name }}</h2>
                            <p class="pricing-card-description">
                                {{ plan.tagline }}
                            </p>
                            <p
                                v-if="getTeamSizeTag(plan)"
                                class="pricing-card-team-size"
                            >
                                {{ getTeamSizeTag(plan) }}
                            </p>
                        </div>
                        <div
                            class="pricing-card-annual"
                            :aria-label="isQuotePlan(plan) ? 'Contact for a quote' : `Annual price with ${getAnnualDiscountPercent(plan)} percent discount`"
                        >
                            <span v-if="isQuotePlan(plan)">Custom</span>
                            <span v-else>
                                {{
                                    formatPrice(
                                        plan.monthlyPriceGbp,
                                        12,
                                        getAnnualDiscountPercent(plan) / 100,
                                    )
                                }}
                            </span>
                            <span class="pricing-card-annual-period">
                                {{ isQuotePlan(plan) ? "pricing" : "/year" }}
                            </span>
                            <template v-if="!isQuotePlan(plan)">
                                <span
                                    v-if="getAnnualDiscountPercent(plan) > 0"
                                    class="pricing-card-savings"
                                >
                                    Save {{ getAnnualDiscountPercent(plan) }}%
                                </span>
                            </template>
                        </div>
                    </div>
                    <div class="pricing-card-price-row">
                        <p
                            v-if="isQuotePlan(plan)"
                            class="pricing-card-quote"
                        >
                            Contact for a quote
                        </p>
                        <p v-else class="pricing-card-price" aria-live="polite">
                            <span class="pricing-card-amount">
                                {{ formatPrice(plan.monthlyPriceGbp, 1) }}
                            </span>
                            <span class="pricing-card-period">/mo</span>
                        </p>
                        <div
                            v-if="!isQuotePlan(plan)"
                            class="pricing-card-currency"
                        >
                            <select
                                v-model="selectedCurrency"
                                :aria-label="`Select currency for ${plan.name}`"
                                :disabled="loading || Boolean(rateError)"
                            >
                                <option
                                    v-for="currency in currencies"
                                    :key="currency.code"
                                    :value="currency.code"
                                >
                                    {{ currency.label }}
                                </option>
                            </select>
                        </div>
                    </div>
                </div>
                <div class="pricing-card-action">
                    <a
                        :aria-describedby="`tier-${plan.id}`"
                        :href="isQuotePlan(plan) ? plan.contactForQuote : plan.href"
                        class="pricing-card-link"
                    >
                        {{ isQuotePlan(plan) ? "Contact us" : "Get started" }}
                    </a>
                </div>
            </article>
        </div>
    </div>
</template>

<style>
.pricing-list {
    width: min(calc(100vw - 2rem), 76rem);
    margin-top: 1.5rem;
}

:root:not([data-theme="dark"]) .pricing-list {
    padding: 1rem 1rem 0.75rem;
    border-radius: 2rem;
    background: linear-gradient(145deg, #f1f2f8, #e4e7f1);
    box-shadow:
        inset 0 1px 0 rgba(255, 255, 255, 0.9),
        0 14px 36px -28px rgba(30, 41, 59, 0.3);
}

.pricing-rate-status {
    min-height: 1.25rem;
    margin: 0 0 0.5rem;
    color: #64748b;
    font-size: 0.75rem;
    text-align: center;
}

.pricing-carousel {
    display: flex;
    gap: 1.5rem;
    overflow-x: auto;
    padding: 1rem 0.5rem 1.5rem;
    overscroll-behavior-x: contain;
    scroll-snap-type: x mandatory;
    scrollbar-color: #94a3b8 transparent;
    scrollbar-width: thin;
    -webkit-overflow-scrolling: touch;
}

.pricing-carousel-controls {
    display: none;
}

.pricing-carousel-arrows {
    display: flex;
    gap: 0.5rem;
}

.pricing-carousel-arrows button {
    display: grid;
    width: 2.5rem;
    height: 2.5rem;
    place-items: center;
    border: 1px solid var(--border);
    border-radius: 50%;
    background: var(--card-bg);
    box-shadow: 0 4px 12px rgba(30, 41, 59, 0.12);
    color: var(--primary);
    cursor: pointer;
    font: inherit;
    transition:
        transform 180ms ease,
        box-shadow 180ms ease;
}

.pricing-carousel-arrows svg {
    width: 1.125rem;
    height: 1.125rem;
}

.pricing-carousel-arrows button:hover {
    transform: translateY(-2px);
    box-shadow: 0 7px 16px rgba(30, 41, 59, 0.18);
}

.pricing-carousel-arrows button:focus-visible {
    outline: 2px solid var(--primary);
    outline-offset: 3px;
}

.pricing-card {
    display: flex;
    flex: 0 0 min(28rem, calc(100vw - 4rem));
    flex-direction: column;
    scroll-snap-align: start;
    border-radius: 1.5rem;
    background: #ffffff;
    color: #000000;
    box-shadow:
        0 24px 34px -20px rgba(15, 23, 42, 0.48),
        0 10px 20px -14px rgba(79, 70, 229, 0.34),
        inset 0 1px 0 rgba(255, 255, 255, 0.9);
    transition:
        transform 220ms ease,
        box-shadow 220ms ease;
}

.pricing-card:hover {
    transform: translateY(-5px);
    box-shadow:
        0 30px 42px -20px rgba(15, 23, 42, 0.5),
        0 14px 26px -14px rgba(79, 70, 229, 0.38),
        0 3px 8px rgba(15, 23, 42, 0.07);
}

.pricing-card-content {
    flex: 1;
    padding: 2rem 1.5rem 1.5rem;
}

.pricing-card-header {
    display: flex;
    align-items: flex-start;
    justify-content: space-between;
    gap: 1rem;
}

.pricing-card-details h2 {
    margin: 0;
    color: #4b5563;
    font-size: 1.125rem;
    font-weight: 500;
    letter-spacing: -0.05em;
}

.pricing-card-description {
    margin-top: 0.5rem;
    color: #6b7280;
    font-size: 0.875rem;
}

.pricing-card-team-size {
    display: inline-flex;
    margin-top: 0.625rem;
    padding: 0.25rem 0.625rem;
    border-radius: 9px;
    background: #eef2ff;
    color: #4338ca;
    font-size: 0.75rem;
    font-weight: 500;
}

.pricing-card-annual {
    display: grid;
    flex: 0 0 auto;
    justify-items: end;
    gap: 0.125rem;
    color: #111827;
    font-size: 0.875rem;
    font-weight: 600;
    text-align: right;
}

.pricing-card-annual-period {
    color: #6b7280;
    font-size: 0.75rem;
    font-weight: 400;
}

.pricing-card-savings {
    padding: 0.125rem 0.375rem;
    border-radius: 9999px;
    background: #ecfdf5;
    color: #047857;
    font-size: 0.6875rem;
    font-weight: 600;
}

.pricing-card-price-row {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 1.75rem;
    margin-top: 1.5rem;
}

.pricing-card-currency {
    display: grid;
    flex: 0 0 auto;
    gap: 0.375rem;
    color: #6b7280;
    font-size: 0.75rem;
}

.pricing-card-currency select {
    padding: 0.5rem 0.625rem;
    border: 1px solid #d1d5db;
    border-radius: 0.625rem;
    background: #ffffff;
    color: #111827;
    font: inherit;
}

.pricing-card-currency select:focus-visible {
    outline: 2px solid #111827;
    outline-offset: 2px;
}

.pricing-card-price {
    margin: 0;
    white-space: nowrap;
}

.pricing-card-quote {
    margin: 0;
    color: #111827;
    font-size: 1.25rem;
    font-weight: 600;
}

.pricing-card-amount {
    color: #000000;
    font-size: clamp(2rem, 10vw, 3rem);
    font-weight: 300;
    letter-spacing: -0.025em;
}

.pricing-card-period {
    color: #6b7280;
    font-size: 1rem;
    font-weight: 500;
}

.pricing-card-action {
    display: flex;
    padding: 0 1.5rem 2rem;
}

.pricing-card-link {
    display: inline-flex;
    width: 100%;
    align-items: center;
    justify-content: center;
    padding: 0.625rem 1.5rem;
    border: 2px solid #000000;
    border-radius: 9999px;
    background: #000000;
    color: #ffffff;
    font-size: 0.875rem;
    text-align: center;
    text-decoration: none;
    transition:
        color 200ms ease,
        background-color 200ms ease;
}

.pricing-card-link:hover {
    background: transparent;
    color: #000000;
}

.pricing-card-link:focus-visible {
    outline: 2px solid #000000;
    outline-offset: 3px;
}

.pricing-carousel::-webkit-scrollbar {
    height: 0.5rem;
}

.pricing-carousel::-webkit-scrollbar-thumb {
    border-radius: 9999px;
    background: #94a3b8;
}

@media (min-width: 640px) {
    .pricing-card-content {
        padding: 2.5rem 2rem 1.5rem;
    }

    .pricing-card-action {
        padding-right: 2rem;
        padding-left: 2rem;
    }
}

@media (min-width: 1024px) {
    .pricing-card-details h2 {
        font-size: 1.875rem;
    }
}

@media (max-width: 700px) {
    .pricing-carousel-controls {
        display: flex;
        align-items: center;
        justify-content: space-between;
        margin: 0 0.5rem 0.25rem;
        color: var(--text-muted);
        font-size: 0.75rem;
        font-weight: 600;
        letter-spacing: 0.06em;
        text-transform: uppercase;
    }
}

@media (max-width: 380px) {
    .pricing-card-price-row {
        gap: 0.75rem;
    }

    .pricing-card-amount {
        font-size: 1.75rem;
    }

    .pricing-card-currency select {
        padding: 0.375rem 0.4rem;
    }
}

@media (prefers-reduced-motion: reduce) {
    .pricing-card,
    .pricing-card-link,
    .pricing-carousel-arrows button {
        transition: none;
    }

    .pricing-card:hover {
        transform: none;
    }

    .pricing-carousel-arrows button:hover {
        transform: none;
    }
}
</style>
