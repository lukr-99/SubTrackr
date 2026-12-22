package com.lukr99.subtrackr.domain.spend

import com.lukr99.subtrackr.domain.currency.ExchangeRateTable
import com.lukr99.subtrackr.domain.currency.OfflineFallback
import com.lukr99.subtrackr.model.Money
import com.lukr99.subtrackr.model.SubStatus
import com.lukr99.subtrackr.model.Subscription
import com.lukr99.subtrackr.model.WorthMode
import com.lukr99.subtrackr.readVector
import com.lukr99.subtrackr.vectorJson
import kotlinx.serialization.Serializable
import org.junit.Assert.assertEquals
import org.junit.Test
import java.math.BigDecimal
import java.math.RoundingMode

class MissingRateVectorTest {

    @Serializable
    data class File(val comparePrecision: Int, val cases: List<Case>)

    @Serializable
    data class Case(
        val id: String,
        val base: String,
        val table: String,
        val ratesPerAnchor: Map<String, String> = emptyMap(),
        val worthThreshold: String,
        val subscriptions: List<Sub>,
        val expected: Expected,
    )

    @Serializable
    data class Sub(
        val id: String,
        val amount: String,
        val currency: String,
        val category: String,
        val usesPerMonth: Double,
        val worthMode: String = "AUTO",
        val status: String = "ACTIVE",
    )

    @Serializable
    data class Expected(
        val monthlyBase: String,
        val yearlyBase: String,
        val missingCurrencies: List<String>,
        val perCurrency: List<Currency>,
        val byCategory: Map<String, String>,
        val perSubscription: List<PerSub>,
    )

    @Serializable
    data class Currency(val currency: String, val monthly: String, val monthlyBase: String?)

    @Serializable
    data class PerSub(val id: String, val monthlyBase: String?, val costPerUse: String?, val verdict: String)

    @Test
    fun summaries_match_vectors() {
        val doc = vectorJson.decodeFromString<File>(readVector("missing-rate.json"))
        fun round(value: BigDecimal?) = value?.setScale(doc.comparePrecision, RoundingMode.HALF_UP)
        fun round(value: String?) = round(value?.let(::BigDecimal))

        for (c in doc.cases) {
            val rates = if (c.table == "offline") {
                OfflineFallback.forAnchor(c.base)
            } else {
                ExchangeRateTable(c.base, c.ratesPerAnchor.mapValues { BigDecimal(it.value) }, "2026-09-25")
            }
            val summary = SpendCalculator.summarize(c.subscriptions.map(::record), c.base, rates, BigDecimal(c.worthThreshold))
            val expected = c.expected

            assertEquals(c.id, round(expected.monthlyBase), round(summary.monthlyBase))
            assertEquals(c.id, round(expected.yearlyBase), round(summary.yearlyBase))
            assertEquals(c.id, expected.missingCurrencies, summary.missingCurrencies)
            assertEquals(
                c.id,
                expected.perCurrency.map { Triple(it.currency, round(it.monthly), round(it.monthlyBase)) },
                summary.perCurrency.sortedBy { it.currency }
                    .map { Triple(it.currency, round(it.monthly), round(it.monthlyBase)) },
            )
            assertEquals(
                c.id,
                expected.byCategory.mapValues { round(it.value) },
                summary.byCategory.associate { it.category to round(it.monthlyBase) },
            )
            assertEquals(
                c.id,
                expected.perSubscription.map { listOf(it.id, round(it.monthlyBase), round(it.costPerUse), it.verdict) },
                summary.perSub.map {
                    listOf(it.subscription.id, round(it.monthlyBase), round(it.costPerUse), it.verdict.name)
                },
            )
        }
    }

    private fun record(s: Sub) = Subscription(
        id = s.id,
        cost = Money.of(BigDecimal(s.amount), s.currency),
        category = s.category,
        usesPerMonth = s.usesPerMonth,
        worthMode = WorthMode.valueOf(s.worthMode),
        status = SubStatus.valueOf(s.status),
    )
}
