export type RegionalCurrency = "GBP" | "USD" | "EUR" | "JPY";

type ExchangeRateResponse = {
    result?: string;
    base_code?: string;
    rates?: Record<string, number>;
};

const euroRegions = new Set([
    "AD", "AT", "AX", "BE", "BG", "BL", "CY", "DE", "EE", "ES", "FI", "FR",
    "GF", "GP", "GR", "HR", "IE", "IT", "LT", "LU", "LV", "MC", "ME", "MF",
    "MQ", "MT", "NL", "PM", "PT", "RE", "SI", "SK", "SM", "TF", "VA", "WF",
    "XK", "YT",
]);

let currency: RegionalCurrency = "GBP";
let rates: Partial<Record<RegionalCurrency, number>> = { GBP: 1 };
let loadPromise: Promise<void> | undefined;

export function getRegionalCurrency(): RegionalCurrency {
    const locales = navigator.languages?.length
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
            // Try the next locale.
        }
    }

    return "GBP";
}

export async function loadRegionalPricing(): Promise<void> {
    if (loadPromise) return loadPromise;

    currency = getRegionalCurrency();
    loadPromise = (async () => {
        try {
            const response = await fetch("https://open.er-api.com/v6/latest/GBP", {
                cache: "no-store",
            });
            if (!response.ok) throw new Error(`HTTP ${response.status}`);

            const data = await response.json() as ExchangeRateResponse;
            if (
                data.result !== "success" ||
                data.base_code !== "GBP" ||
                !data.rates
            ) {
                throw new Error("Invalid exchange-rate response");
            }

            const nextRates: Partial<Record<RegionalCurrency, number>> = {
                GBP: data.rates.GBP,
                USD: data.rates.USD,
                EUR: data.rates.EUR,
                JPY: data.rates.JPY,
            };
            for (const rate of Object.values(nextRates)) {
                if (!Number.isFinite(rate) || (rate ?? 0) <= 0) {
                    throw new Error("Invalid exchange rate");
                }
            }
            rates = nextRates;
        } catch {
            currency = "GBP";
            rates = { GBP: 1 };
        }
    })();

    return loadPromise;
}

export function formatRegionalPrice(priceGbp: number | null | undefined): string {
    if (typeof priceGbp !== "number" || !Number.isFinite(priceGbp)) {
        return "Price not listed";
    }

    const rate = rates[currency] ?? 1;
    return new Intl.NumberFormat(undefined, {
        style: "currency",
        currency,
        maximumFractionDigits: currency === "JPY" ? 0 : 0,
    }).format(priceGbp * rate);
}
